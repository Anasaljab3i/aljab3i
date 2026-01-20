using System;
using System.IO;
using Microsoft.Data.Sqlite;
using System.Linq;

class Program
{
    static int Main(string[] args)
    {
        var bankName = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "Sample Bank";
        var undo = args.Contains("--undo");
        var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".."));
        var dbPath = Path.Combine(root, "expressbooks-dev.db");
        if (!File.Exists(dbPath)) { Console.WriteLine("DB not found: " + dbPath); return 2; }
        Console.WriteLine((undo?"Undoing posts for":"Posting rows for") + " bank: " + bankName);
        var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        using var conn = new SqliteConnection(cs);
        conn.Open();

        if (!undo)
        {
            var selBank = conn.CreateCommand(); selBank.CommandText = "SELECT Id FROM BankAccounts WHERE Name = $n LIMIT 1;"; selBank.Parameters.AddWithValue("$n", bankName);
            var bObj = selBank.ExecuteScalar(); if (bObj == null) { Console.WriteLine("Bank not found: " + bankName); return 1; }
            var bankId = Convert.ToInt64(bObj);
            // determine company id for this bank account if present
            long companyId = 1;
            try
            {
                var p = conn.CreateCommand(); p.CommandText = "PRAGMA table_info('BankAccounts');";
                using var pr = p.ExecuteReader();
                bool hasCompany = false;
                while (pr.Read()) { if (pr.GetString(1).Equals("CompanyId", StringComparison.OrdinalIgnoreCase)) { hasCompany = true; break; } }
                if (hasCompany)
                {
                    var q = conn.CreateCommand(); q.CommandText = "SELECT CompanyId FROM BankAccounts WHERE Id = $id LIMIT 1;"; q.Parameters.AddWithValue("$id", bankId);
                    var cobj = q.ExecuteScalar(); if (cobj != null) companyId = Convert.ToInt64(cobj);
                }
            }
            catch { companyId = 1; }
            var sel = conn.CreateCommand(); sel.CommandText = "SELECT Id, Date, Description, Party, \"Out\", \"In\" FROM BankFeed WHERE BankAccountId = $b AND Posted = 0 AND Deleted = 0;"; sel.Parameters.AddWithValue("$b", bankId);
            using var rdr = sel.ExecuteReader();
            var rows = new System.Collections.Generic.List<dynamic>();
            while (rdr.Read()) rows.Add(new { Id = rdr.GetInt64(0), Date = rdr.GetString(1), Description = rdr.IsDBNull(2)?string.Empty:rdr.GetString(2), Party = rdr.IsDBNull(3)?string.Empty:rdr.GetString(3), Out = rdr.IsDBNull(4)?0.0:rdr.GetDouble(4), In = rdr.IsDBNull(5)?0.0:rdr.GetDouble(5) });
            if (!rows.Any()) { Console.WriteLine("No unposted rows found."); return 0; }
            using var tx = conn.BeginTransaction();
            foreach (var r in rows)
            {
                // find or create bank ledger account (simple: use Accounts.Code like '1010' or create)
                long bankLedgerId = FindOrCreateBankLedgerAccount(conn, bankId);
                // Choose a category account - pick first Expense or Income account as placeholder
                long categoryId = FindDefaultCategory(conn);
                // Generate lines (mirror BankImportHelpers)
                var lines = GenerateJournalLinesForFeed(r, categoryId, bankLedgerId);
                // Insert JournalEntry - handle DBs that may lack CreatedAt column
                var hasCreatedAt = false;
                try
                {
                    var pragma = conn.CreateCommand(); pragma.CommandText = "PRAGMA table_info('JournalEntries');";
                    using var pR = pragma.ExecuteReader();
                    while (pR.Read()) { var col = pR.GetString(1); if (col.Equals("CreatedAt", StringComparison.OrdinalIgnoreCase)) { hasCreatedAt = true; break; } }
                }
                catch { hasCreatedAt = false; }
                var jCmd = conn.CreateCommand();
                // Insert with CompanyId if schema requires it
                var hasCompanyIdColumn = false;
                try
                {
                    var pj = conn.CreateCommand(); pj.CommandText = "PRAGMA table_info('JournalEntries');";
                    using var prj = pj.ExecuteReader();
                    while (prj.Read()) { if (prj.GetString(1).Equals("CompanyId", StringComparison.OrdinalIgnoreCase)) { hasCompanyIdColumn = true; break; } }
                }
                catch { hasCompanyIdColumn = false; }
                if (hasCompanyIdColumn)
                {
                    if (hasCreatedAt)
                    {
                        jCmd.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description, CreatedAt) VALUES ($comp,$d,$desc,$c);";
                        jCmd.Parameters.AddWithValue("$comp", companyId);
                        jCmd.Parameters.AddWithValue("$d", r.Date);
                        jCmd.Parameters.AddWithValue("$desc", r.Description ?? r.Party ?? "Bank import");
                        jCmd.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o"));
                    }
                    else
                    {
                        jCmd.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description) VALUES ($comp,$d,$desc);";
                        jCmd.Parameters.AddWithValue("$comp", companyId);
                        jCmd.Parameters.AddWithValue("$d", r.Date);
                        jCmd.Parameters.AddWithValue("$desc", r.Description ?? r.Party ?? "Bank import");
                    }
                }
                else
                {
                    if (hasCreatedAt)
                    {
                        jCmd.CommandText = "INSERT INTO JournalEntries (Date, Description, CreatedAt) VALUES ($d,$desc,$c);";
                        jCmd.Parameters.AddWithValue("$d", r.Date);
                        jCmd.Parameters.AddWithValue("$desc", r.Description ?? r.Party ?? "Bank import");
                        jCmd.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o"));
                    }
                    else
                    {
                        jCmd.CommandText = "INSERT INTO JournalEntries (Date, Description) VALUES ($d,$desc);";
                        jCmd.Parameters.AddWithValue("$d", r.Date);
                        jCmd.Parameters.AddWithValue("$desc", r.Description ?? r.Party ?? "Bank import");
                    }
                }
                jCmd.ExecuteNonQuery();
                var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); var journalId = lidObj != null ? Convert.ToInt64(lidObj) : 0L;
                // detect if JournalLines has a Description column
                bool jlHasDescription = false;
                try
                {
                    var pj = conn.CreateCommand(); pj.CommandText = "PRAGMA table_info('JournalLines');";
                    using var prj = pj.ExecuteReader();
                    while (prj.Read()) { if (prj.GetString(1).Equals("Description", StringComparison.OrdinalIgnoreCase)) { jlHasDescription = true; break; } }
                }
                catch { jlHasDescription = false; }
                foreach (var l in lines)
                {
                    var aid = l.Item1; var ldesc = l.Item2; var ldr = l.Item3; var lcr = l.Item4;
                    if (jlHasDescription)
                    {
                        var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Description, Debit, Credit) VALUES ($jid,$aid,$desc,$dr,$cr);";
                        ins.Parameters.AddWithValue("$jid", journalId); ins.Parameters.AddWithValue("$aid", aid); ins.Parameters.AddWithValue("$desc", ldesc); ins.Parameters.AddWithValue("$dr", ldr); ins.Parameters.AddWithValue("$cr", lcr); ins.ExecuteNonQuery();
                    }
                    else
                    {
                        var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Debit, Credit) VALUES ($jid,$aid,$dr,$cr);";
                        ins.Parameters.AddWithValue("$jid", journalId); ins.Parameters.AddWithValue("$aid", aid); ins.Parameters.AddWithValue("$dr", ldr); ins.Parameters.AddWithValue("$cr", lcr); ins.ExecuteNonQuery();
                    }
                }
                var up = conn.CreateCommand(); up.CommandText = "UPDATE BankFeed SET Posted = 1, PostedJournalEntryId = $jid WHERE Id = $id;"; up.Parameters.AddWithValue("$jid", journalId); up.Parameters.AddWithValue("$id", r.Id); up.ExecuteNonQuery();
                Console.WriteLine($"Posted feed Id={r.Id} -> journal {journalId}");
            }
            tx.Commit();
            Console.WriteLine("Posting complete.");
        }
        else
        {
            // undo: find JournalEntries created by this bank's feed via PostedJournalEntryId
            var sel = conn.CreateCommand(); sel.CommandText = "SELECT Id, PostedJournalEntryId FROM BankFeed WHERE Posted = 1 AND PostedJournalEntryId IS NOT NULL AND BankAccountId IN (SELECT Id FROM BankAccounts WHERE Name = $n);"; sel.Parameters.AddWithValue("$n", bankName);
            using var rdr = sel.ExecuteReader();
            var pairs = new System.Collections.Generic.List<(long feedId, long jid)>();
            while (rdr.Read()) pairs.Add((rdr.GetInt64(0), rdr.IsDBNull(1)?0:Convert.ToInt64(rdr.GetValue(1))));
            if (!pairs.Any()) { Console.WriteLine("No posted rows found for undo."); return 0; }
            using var tx = conn.BeginTransaction();
            foreach (var p in pairs)
            {
                if (p.jid != 0)
                {
                    var delLines = conn.CreateCommand(); delLines.CommandText = "DELETE FROM JournalLines WHERE JournalEntryId = $jid;"; delLines.Parameters.AddWithValue("$jid", p.jid); delLines.ExecuteNonQuery();
                    var delEntry = conn.CreateCommand(); delEntry.CommandText = "DELETE FROM JournalEntries WHERE Id = $jid;"; delEntry.Parameters.AddWithValue("$jid", p.jid); delEntry.ExecuteNonQuery();
                }
                var upd = conn.CreateCommand(); upd.CommandText = "UPDATE BankFeed SET Posted = 0, PostedJournalEntryId = NULL WHERE Id = $id;"; upd.Parameters.AddWithValue("$id", p.feedId); upd.ExecuteNonQuery();
                Console.WriteLine($"Undid feed Id={p.feedId} (deleted journal {p.jid})");
            }
            tx.Commit();
            Console.WriteLine("Undo complete.");
        }

        return 0;
    }

    static long FindOrCreateBankLedgerAccount(SqliteConnection conn, long bankAccountId)
    {
        try
        {
            var cmd = conn.CreateCommand(); cmd.CommandText = "SELECT Name FROM BankAccounts WHERE Id = $id LIMIT 1;"; cmd.Parameters.AddWithValue("$id", bankAccountId);
            var nameObj = cmd.ExecuteScalar(); var bankName = nameObj == null ? "Bank" : Convert.ToString(nameObj);
            var f = conn.CreateCommand(); f.CommandText = "SELECT Id FROM Accounts WHERE Name LIKE $n LIMIT 1;"; f.Parameters.AddWithValue("$n", "%" + bankName + "%"); var idObj = f.ExecuteScalar(); if (idObj != null) return Convert.ToInt64(idObj);
            var c = conn.CreateCommand(); c.CommandText = "SELECT Id FROM Accounts WHERE Code LIKE '10%' LIMIT 1;"; var id2 = c.ExecuteScalar(); if (id2 != null) return Convert.ToInt64(id2);
            var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO Accounts (Code, Name) VALUES ($c,$n);"; ins.Parameters.AddWithValue("$c", "1010"); ins.Parameters.AddWithValue("$n", bankName + " (Bank)"); ins.ExecuteNonQuery(); var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); return lidObj != null ? Convert.ToInt64(lidObj) : 0L;
        }
        catch { return 0; }
    }

    static long FindDefaultCategory(SqliteConnection conn)
    {
        try
        {
            var cmd = conn.CreateCommand(); cmd.CommandText = "SELECT Id FROM Accounts WHERE Type = 'Expense' ORDER BY Id LIMIT 1;"; var o = cmd.ExecuteScalar(); if (o != null) return Convert.ToInt64(o);
            var c = conn.CreateCommand(); c.CommandText = "SELECT Id FROM Accounts ORDER BY Id LIMIT 1;"; var o2 = c.ExecuteScalar(); return o2 != null ? Convert.ToInt64(o2) : 1;
        }
        catch { return 1; }
    }

    static System.Collections.Generic.List<(long accountId, string desc, double debit, double credit)> GenerateJournalLinesForFeed(dynamic feedRow, long categoryAccountId, long bankLedgerAccountId)
    {
        var list = new System.Collections.Generic.List<(long, string, double, double)>();
        double outv = Convert.ToDouble(feedRow.Out);
        double inv = Convert.ToDouble(feedRow.In);
        var desc = feedRow.Description ?? feedRow.Party ?? "Bank import";
        if (outv > 0)
        {
            list.Add((categoryAccountId, desc, outv, 0));
            list.Add((bankLedgerAccountId, desc, 0, outv));
        }
        else if (inv > 0)
        {
            list.Add((bankLedgerAccountId, desc, inv, 0));
            list.Add((categoryAccountId, desc, 0, inv));
        }
        return list;
    }
}
