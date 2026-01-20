using System;
using System.IO;
using Microsoft.Data.Sqlite;
using System.Linq;

class Program
{
    static int Main(string[] args)
    {
        var repoRoot = Directory.GetCurrentDirectory();
        // Platform: this tool runs with working dir = tools/smoke-import, move up to repo root
        var root = Path.GetFullPath(Path.Combine(repoRoot, "..", "..", ".."));
        var dbPath = Path.Combine(root, "expressbooks-dev.db");
        Console.WriteLine($"Using DB: {dbPath}");

        var outDir = Path.Combine(Path.GetTempPath(), "expressbooks-imports");
        Directory.CreateDirectory(outDir);
        var sample = Path.Combine(outDir, "sample-bank.csv");
        File.WriteAllLines(sample, new[] {
            "Date,Type,Check,Description,Party,Out,In,BankAccount",
            "01/10/2026,, ,Coffee Shop,Barista,-5.50,0.00,Sample Bank",
            "01/12/2026,, ,Client Payment,Client Inc,0.00,1500.00,Sample Bank",
            "01/15/2026,, ,Office Supplies,Stationers,-45.99,0.00,Sample Bank"
        });
        Console.WriteLine($"Wrote sample CSV: {sample}");

        try
        {
            var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
            using var conn = new SqliteConnection(cs);
            conn.Open();
            // Assume existing DB schema created by the app; skip DDL here to avoid conflicts.
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1;";
            cmd.ExecuteNonQuery();

            var lines = File.ReadAllLines(sample);
            using var tx = conn.BeginTransaction();
            foreach (var ln in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(ln)) continue;
                var parts = ParseCsvLine(ln);
                if (parts.Length < 8) continue;
                var date = parts[0];
                var desc = parts[3];
                var party = parts[4];
                var outv = ParseMoney(parts[5]);
                var inv = ParseMoney(parts[6]);
                var bankName = parts[7];
                // find or insert bank
                var find = conn.CreateCommand(); find.CommandText = "SELECT Id FROM BankAccounts WHERE Name = $n LIMIT 1;"; find.Parameters.AddWithValue("$n", bankName);
                var idObj = find.ExecuteScalar();
                long bankId;
                if (idObj == null)
                {
                    var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO BankAccounts (Name) VALUES ($n);"; ins.Parameters.AddWithValue("$n", bankName); ins.ExecuteNonQuery();
                    var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); bankId = lidObj != null ? Convert.ToInt64(lidObj) : 0L;
                }
                else bankId = Convert.ToInt64(idObj);

                var insLine = conn.CreateCommand();
                insLine.CommandText = "INSERT INTO BankFeed (BankAccountId, Date, Type, CheckNumber, Description, Party, \"Out\", \"In\", CategoryAccountId) VALUES ($b,$d,$t,$c,$desc,$p,$o,$i,$cat);";
                insLine.Parameters.AddWithValue("$b", bankId);
                insLine.Parameters.AddWithValue("$d", date);
                insLine.Parameters.AddWithValue("$t", string.Empty);
                insLine.Parameters.AddWithValue("$c", string.Empty);
                insLine.Parameters.AddWithValue("$desc", desc);
                insLine.Parameters.AddWithValue("$p", party);
                insLine.Parameters.AddWithValue("$o", outv);
                insLine.Parameters.AddWithValue("$i", inv);
                insLine.Parameters.AddWithValue("$cat", DBNull.Value);
                insLine.ExecuteNonQuery();
            }
            tx.Commit();

            var cntCmd = conn.CreateCommand(); cntCmd.CommandText = "SELECT COUNT(1) FROM BankFeed;"; var cnt = Convert.ToInt64(cntCmd.ExecuteScalar());
            Console.WriteLine($"Inserted sample rows. BankFeed count={cnt}");
        }
        catch (Exception ex)
        {
            Console.WriteLine("Import failed: " + ex);
            return 2;
        }

        return 0;
    }

    static double ParseMoney(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0.0;
        var t = s.Replace("$", "").Replace(",", "").Replace("(", "-").Replace(")", "").Trim();
        if (double.TryParse(t, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v)) return v;
        return 0.0;
    }

    static string[] ParseCsvLine(string ln)
    {
        // naive split (our sample has no commas in fields)
        return ln.Split(',').Select(p => p.Trim()).ToArray();
    }
}
