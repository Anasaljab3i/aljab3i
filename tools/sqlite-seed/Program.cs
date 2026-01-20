using Microsoft.Data.Sqlite;
using System;
using System.IO;

var dbPath = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db");
dbPath = Path.GetFullPath(dbPath);
Console.WriteLine($"Creating/Opening SQLite DB at: {dbPath}");

var connString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();

using (var conn = new SqliteConnection(connString))
{
    conn.Open();

    var cmd = conn.CreateCommand();

    cmd.CommandText = @"
    PRAGMA foreign_keys = ON;

    CREATE TABLE IF NOT EXISTS Companies (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        Name TEXT NOT NULL,
        Owner TEXT NULL,
        BusinessType TEXT NULL
    );

    CREATE TABLE IF NOT EXISTS Clients (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NULL,
        Name TEXT NOT NULL,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE SET NULL
    );
    ";
    cmd.ExecuteNonQuery();

    // Additional domain tables
    cmd.CommandText = @"
    CREATE TABLE IF NOT EXISTS Accounts (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NOT NULL,
        Code TEXT NOT NULL,
        Name TEXT NOT NULL,
        Type TEXT NULL,
        Balance REAL DEFAULT 0,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS JournalEntries (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NOT NULL,
        Date TEXT NOT NULL,
        Description TEXT NULL,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS JournalLines (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        JournalEntryId INTEGER NOT NULL,
        AccountId INTEGER NOT NULL,
        Debit REAL DEFAULT 0,
        Credit REAL DEFAULT 0,
        FOREIGN KEY(JournalEntryId) REFERENCES JournalEntries(Id) ON DELETE CASCADE,
        FOREIGN KEY(AccountId) REFERENCES Accounts(Id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS TaxRates (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        Name TEXT NOT NULL,
        Rate REAL NOT NULL
    );

    CREATE TABLE IF NOT EXISTS Suppliers (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NULL,
        Name TEXT NOT NULL,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE SET NULL
    );

    CREATE TABLE IF NOT EXISTS Invoices (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NOT NULL,
        ClientId INTEGER NOT NULL,
        Date TEXT NOT NULL,
        Total REAL NOT NULL,
        Status TEXT NOT NULL,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE CASCADE,
        FOREIGN KEY(ClientId) REFERENCES Clients(Id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS InvoiceLines (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        InvoiceId INTEGER NOT NULL,
        AccountId INTEGER NOT NULL,
        Description TEXT NULL,
        Quantity REAL DEFAULT 1,
        UnitAmount REAL DEFAULT 0,
        LineTotal REAL DEFAULT 0,
        FOREIGN KEY(InvoiceId) REFERENCES Invoices(Id) ON DELETE CASCADE,
        FOREIGN KEY(AccountId) REFERENCES Accounts(Id) ON DELETE CASCADE
    );

    CREATE TABLE IF NOT EXISTS Payments (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        CompanyId INTEGER NOT NULL,
        InvoiceId INTEGER NULL,
        Date TEXT NOT NULL,
        Amount REAL NOT NULL,
        Method TEXT NULL,
        FOREIGN KEY(CompanyId) REFERENCES Companies(Id) ON DELETE CASCADE,
        FOREIGN KEY(InvoiceId) REFERENCES Invoices(Id) ON DELETE SET NULL
    );
    ";
    cmd.ExecuteNonQuery();

    // Seed companies if empty
    cmd.CommandText = "SELECT COUNT(1) FROM Companies;";
    var companiesCount = Convert.ToInt32(cmd.ExecuteScalar());
    if (companiesCount == 0)
    {
        Console.WriteLine("Seeding Companies and Clients...");
        using var tx = conn.BeginTransaction();
        var insertCompany = conn.CreateCommand();
        insertCompany.CommandText = "INSERT INTO Companies (Name, Owner, BusinessType) VALUES ($n,$o,$b);";
        insertCompany.Parameters.AddWithValue("$n", "Acme Corporation");
        insertCompany.Parameters.AddWithValue("$o", "Alice Owner");
        insertCompany.Parameters.AddWithValue("$b", "LLC");
        insertCompany.ExecuteNonQuery();

        insertCompany.Parameters["$n"].Value = "Beta Accounting";
        insertCompany.Parameters["$o"].Value = "Bob Baker";
        insertCompany.Parameters["$b"].Value = "Sole Proprietorship";
        insertCompany.ExecuteNonQuery();

        // get ids
        var getIds = conn.CreateCommand();
        getIds.CommandText = "SELECT Id FROM Companies ORDER BY Id;";
        var ids = new System.Collections.Generic.List<long>();
        using (var rdr = getIds.ExecuteReader())
        {
            while (rdr.Read()) ids.Add(rdr.GetInt64(0));
        }

        var insertClient = conn.CreateCommand();
        insertClient.CommandText = "INSERT INTO Clients (CompanyId, Name) VALUES ($c,$n);";
        insertClient.Parameters.AddWithValue("$c", ids[0]);
        insertClient.Parameters.AddWithValue("$n", "Client A");
        insertClient.ExecuteNonQuery();

        insertClient.Parameters["$c"].Value = ids[1];
        insertClient.Parameters["$n"].Value = "Client B";
        insertClient.ExecuteNonQuery();

        // Add a couple more clients for company 1
        insertClient.Parameters["$c"].Value = ids[0];
        insertClient.Parameters["$n"].Value = "Client C";
        insertClient.ExecuteNonQuery();

        insertClient.Parameters["$n"].Value = "Client D";
        insertClient.ExecuteNonQuery();

        // Seed a fuller chart of accounts
        var insertAccount = conn.CreateCommand();
        insertAccount.CommandText = "INSERT INTO Accounts (CompanyId, Code, Name, Type, Balance) VALUES ($c,$code,$name,$type,$bal);";

        // Company 1 chart
        insertAccount.Parameters.AddWithValue("$c", ids[0]);
        insertAccount.Parameters.AddWithValue("$code", "1000"); insertAccount.Parameters.AddWithValue("$name", "Cash"); insertAccount.Parameters.AddWithValue("$type", "Asset"); insertAccount.Parameters.AddWithValue("$bal", 10000.00); insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "1010"; insertAccount.Parameters["$name"].Value = "Accounts Receivable"; insertAccount.Parameters["$type"].Value = "Asset"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "1020"; insertAccount.Parameters["$name"].Value = "Bank"; insertAccount.Parameters["$type"].Value = "Asset"; insertAccount.Parameters["$bal"].Value = 25000.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "1200"; insertAccount.Parameters["$name"].Value = "Inventory"; insertAccount.Parameters["$type"].Value = "Asset"; insertAccount.Parameters["$bal"].Value = 5000.0; insertAccount.ExecuteNonQuery();

        insertAccount.Parameters["$code"].Value = "2000"; insertAccount.Parameters["$name"].Value = "Accounts Payable"; insertAccount.Parameters["$type"].Value = "Liability"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();

        insertAccount.Parameters["$code"].Value = "3000"; insertAccount.Parameters["$name"].Value = "Owner's Capital"; insertAccount.Parameters["$type"].Value = "Equity"; insertAccount.Parameters["$bal"].Value = 15000.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "3100"; insertAccount.Parameters["$name"].Value = "Retained Earnings"; insertAccount.Parameters["$type"].Value = "Equity"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();

        insertAccount.Parameters["$code"].Value = "4000"; insertAccount.Parameters["$name"].Value = "Sales Revenue"; insertAccount.Parameters["$type"].Value = "Income"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "4010"; insertAccount.Parameters["$name"].Value = "Other Income"; insertAccount.Parameters["$type"].Value = "Income"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();

        insertAccount.Parameters["$code"].Value = "5000"; insertAccount.Parameters["$name"].Value = "Cost of Goods Sold"; insertAccount.Parameters["$type"].Value = "Expense"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "6000"; insertAccount.Parameters["$name"].Value = "Wages"; insertAccount.Parameters["$type"].Value = "Expense"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "6100"; insertAccount.Parameters["$name"].Value = "Rent"; insertAccount.Parameters["$type"].Value = "Expense"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "6200"; insertAccount.Parameters["$name"].Value = "Utilities"; insertAccount.Parameters["$type"].Value = "Expense"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "6300"; insertAccount.Parameters["$name"].Value = "Office Supplies"; insertAccount.Parameters["$type"].Value = "Expense"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();

        // Company 2: smaller chart
        insertAccount.Parameters["$c"].Value = ids[1];
        insertAccount.Parameters["$code"].Value = "1000"; insertAccount.Parameters["$name"].Value = "Cash"; insertAccount.Parameters["$type"].Value = "Asset"; insertAccount.Parameters["$bal"].Value = 5000.00; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "1010"; insertAccount.Parameters["$name"].Value = "Accounts Receivable"; insertAccount.Parameters["$type"].Value = "Asset"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();
        insertAccount.Parameters["$code"].Value = "4000"; insertAccount.Parameters["$name"].Value = "Sales Revenue"; insertAccount.Parameters["$type"].Value = "Income"; insertAccount.Parameters["$bal"].Value = 0.0; insertAccount.ExecuteNonQuery();

        // Seed tax rates
        var insertTax = conn.CreateCommand();
        insertTax.CommandText = "INSERT INTO TaxRates (Name, Rate) VALUES ($n,$r);";
        insertTax.Parameters.AddWithValue("$n", "Standard VAT");
        insertTax.Parameters.AddWithValue("$r", 0.15);
        insertTax.ExecuteNonQuery();

        // Seed suppliers
        var insertSupplier = conn.CreateCommand();
        insertSupplier.CommandText = "INSERT INTO Suppliers (CompanyId, Name) VALUES ($c,$n);";
        insertSupplier.Parameters.AddWithValue("$c", ids[0]);
        insertSupplier.Parameters.AddWithValue("$n", "SupplyCo Ltd");
        insertSupplier.ExecuteNonQuery();

        insertSupplier.Parameters["$c"].Value = ids[1];
        insertSupplier.Parameters["$n"].Value = "Office Goods Inc";
        insertSupplier.ExecuteNonQuery();

        // Seed a journal entry for company 1
        var insertJE = conn.CreateCommand();
        insertJE.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description) VALUES ($c,$d,$desc);";
        insertJE.Parameters.AddWithValue("$c", ids[0]);
        insertJE.Parameters.AddWithValue("$d", DateTime.UtcNow.ToString("o"));
        insertJE.Parameters.AddWithValue("$desc", "Initial sale");
        insertJE.ExecuteNonQuery();

        // get journal entry id
        var jeIdCmd = conn.CreateCommand();
        jeIdCmd.CommandText = "SELECT Id FROM JournalEntries WHERE CompanyId = $c ORDER BY Id DESC LIMIT 1;";
        jeIdCmd.Parameters.AddWithValue("$c", ids[0]);
        var jeId = (long)jeIdCmd.ExecuteScalar();

        // get account ids for company 1
        var accCmd = conn.CreateCommand();
        accCmd.CommandText = "SELECT Id, Code FROM Accounts WHERE CompanyId = $c ORDER BY Id;";
        accCmd.Parameters.AddWithValue("$c", ids[0]);
        var accIds = new System.Collections.Generic.List<long>();
        using (var ar = accCmd.ExecuteReader())
        {
            while (ar.Read()) accIds.Add(ar.GetInt64(0));
        }

        var insertLine = conn.CreateCommand();
        insertLine.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Debit, Credit) VALUES ($je,$acc,$d,$c);";
        insertLine.Parameters.AddWithValue("$je", jeId);
        insertLine.Parameters.AddWithValue("$acc", accIds[0]); // Cash debit
        insertLine.Parameters.AddWithValue("$d", 1000.0);
        insertLine.Parameters.AddWithValue("$c", 0.0);
        insertLine.ExecuteNonQuery();

        insertLine.Parameters["$acc"].Value = accIds[1]; // Sales credit
        insertLine.Parameters["$d"].Value = 0.0;
        insertLine.Parameters["$c"].Value = 1000.0;
        insertLine.ExecuteNonQuery();

        tx.Commit();
    }
    else
    {
        Console.WriteLine($"Companies already seeded: {companiesCount}");
    }

    // Ensure each company has a fuller chart of accounts (insert missing codes)
    var getCompanies = conn.CreateCommand();
    getCompanies.CommandText = "SELECT Id FROM Companies ORDER BY Id;";
    var companyIds = new System.Collections.Generic.List<long>();
    using (var r = getCompanies.ExecuteReader()) { while (r.Read()) companyIds.Add(r.GetInt64(0)); }

    var desiredAccounts = new[] {
        (Code: "1000", Name: "Cash", Type: "Asset", Balance: 0.0),
        (Code: "1010", Name: "Accounts Receivable", Type: "Asset", Balance: 0.0),
        (Code: "1020", Name: "Bank", Type: "Asset", Balance: 0.0),
        (Code: "1200", Name: "Inventory", Type: "Asset", Balance: 0.0),
        (Code: "2000", Name: "Accounts Payable", Type: "Liability", Balance: 0.0),
        (Code: "3000", Name: "Owner's Capital", Type: "Equity", Balance: 0.0),
        (Code: "3100", Name: "Retained Earnings", Type: "Equity", Balance: 0.0),
        (Code: "4000", Name: "Sales Revenue", Type: "Income", Balance: 0.0),
        (Code: "4010", Name: "Other Income", Type: "Income", Balance: 0.0),
        (Code: "5000", Name: "Cost of Goods Sold", Type: "Expense", Balance: 0.0),
        (Code: "6000", Name: "Wages", Type: "Expense", Balance: 0.0),
        (Code: "6100", Name: "Rent", Type: "Expense", Balance: 0.0),
        (Code: "6200", Name: "Utilities", Type: "Expense", Balance: 0.0),
        (Code: "6300", Name: "Office Supplies", Type: "Expense", Balance: 0.0)
    };

    using (var txEnsure = conn.BeginTransaction())
    {
        foreach (var cid in companyIds)
        {
            foreach (var a in desiredAccounts)
            {
                var exists = conn.CreateCommand();
                exists.CommandText = "SELECT COUNT(1) FROM Accounts WHERE CompanyId = $c AND Code = $code;";
                exists.Parameters.AddWithValue("$c", cid);
                exists.Parameters.AddWithValue("$code", a.Code);
                var ex = Convert.ToInt32(exists.ExecuteScalar());
                if (ex == 0)
                {
                    var ins = conn.CreateCommand();
                    ins.CommandText = "INSERT INTO Accounts (CompanyId, Code, Name, Type, Balance) VALUES ($c,$code,$name,$type,$bal);";
                    ins.Parameters.AddWithValue("$c", cid);
                    ins.Parameters.AddWithValue("$code", a.Code);
                    ins.Parameters.AddWithValue("$name", a.Name);
                    ins.Parameters.AddWithValue("$type", a.Type);
                    // give company 1 some opening balances
                    var bal = (cid == companyIds[0]) ? (a.Code == "1000" ? 10000.0 : a.Balance) : (a.Code == "1000" ? 5000.0 : a.Balance);
                    ins.Parameters.AddWithValue("$bal", bal);
                    ins.ExecuteNonQuery();
                }
            }
        }
        txEnsure.Commit();
    }

    // Seed additional domain data if missing (run regardless of companies block)
    // Seed accounts if none
    cmd.CommandText = "SELECT COUNT(1) FROM Accounts;";
    var accountsCount = 0;
    try { accountsCount = Convert.ToInt32(cmd.ExecuteScalar()); } catch { accountsCount = 0; }
    if (accountsCount == 0)
    {
        Console.WriteLine("Seeding Accounts, TaxRates, JournalEntries and JournalLines...");
        using var tx2 = conn.BeginTransaction();
        // find company ids
        var getIds2 = conn.CreateCommand();
        getIds2.CommandText = "SELECT Id FROM Companies ORDER BY Id;";
        var ids2 = new System.Collections.Generic.List<long>();
        using (var rdr2 = getIds2.ExecuteReader()) { while (rdr2.Read()) ids2.Add(rdr2.GetInt64(0)); }

        if (ids2.Count >= 1)
        {
            var insertAccount = conn.CreateCommand();
            insertAccount.CommandText = "INSERT INTO Accounts (CompanyId, Code, Name, Type, Balance) VALUES ($c,$code,$name,$type,$bal);";
            insertAccount.Parameters.AddWithValue("$c", ids2[0]);
            insertAccount.Parameters.AddWithValue("$code", "1000");
            insertAccount.Parameters.AddWithValue("$name", "Cash");
            insertAccount.Parameters.AddWithValue("$type", "Asset");
            insertAccount.Parameters.AddWithValue("$bal", 10000.00);
            insertAccount.ExecuteNonQuery();

            insertAccount.Parameters["$code"].Value = "2000";
            insertAccount.Parameters["$name"].Value = "Sales Revenue";
            insertAccount.Parameters["$type"].Value = "Income";
            insertAccount.Parameters["$bal"].Value = 0.0;
            insertAccount.ExecuteNonQuery();
        }

        if (ids2.Count >= 2)
        {
            var insertAccount = conn.CreateCommand();
            insertAccount.CommandText = "INSERT INTO Accounts (CompanyId, Code, Name, Type, Balance) VALUES ($c,$code,$name,$type,$bal);";
            insertAccount.Parameters.AddWithValue("$c", ids2[1]);
            insertAccount.Parameters.AddWithValue("$code", "1000");
            insertAccount.Parameters.AddWithValue("$name", "Cash");
            insertAccount.Parameters.AddWithValue("$type", "Asset");
            insertAccount.Parameters.AddWithValue("$bal", 5000.00);
            insertAccount.ExecuteNonQuery();
        }

        var insertTax2 = conn.CreateCommand();
        insertTax2.CommandText = "INSERT INTO TaxRates (Name, Rate) VALUES ($n,$r);";
        insertTax2.Parameters.AddWithValue("$n", "Standard VAT");
        insertTax2.Parameters.AddWithValue("$r", 0.15);
        insertTax2.ExecuteNonQuery();

        // Seed a journal entry for first company
        if (ids2.Count >= 1)
        {
            var insertJE = conn.CreateCommand();
            insertJE.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description) VALUES ($c,$d,$desc);";
            insertJE.Parameters.AddWithValue("$c", ids2[0]);
            insertJE.Parameters.AddWithValue("$d", DateTime.UtcNow.ToString("o"));
            insertJE.Parameters.AddWithValue("$desc", "Initial sale");
            insertJE.ExecuteNonQuery();

            var jeIdCmd = conn.CreateCommand();
            jeIdCmd.CommandText = "SELECT Id FROM JournalEntries WHERE CompanyId = $c ORDER BY Id DESC LIMIT 1;";
            jeIdCmd.Parameters.AddWithValue("$c", ids2[0]);
            var jeIdObj = jeIdCmd.ExecuteScalar();
            if (jeIdObj != null)
            {
                var jeId = Convert.ToInt64(jeIdObj);
                // get account ids for company 1
                var accCmd = conn.CreateCommand();
                accCmd.CommandText = "SELECT Id FROM Accounts WHERE CompanyId = $c ORDER BY Id;";
                accCmd.Parameters.AddWithValue("$c", ids2[0]);
                var accIds = new System.Collections.Generic.List<long>();
                using (var ar = accCmd.ExecuteReader()) { while (ar.Read()) accIds.Add(ar.GetInt64(0)); }

                if (accIds.Count >= 2)
                {
                    var insertLine = conn.CreateCommand();
                    insertLine.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Debit, Credit) VALUES ($je,$acc,$d,$c);";
                    insertLine.Parameters.AddWithValue("$je", jeId);
                    insertLine.Parameters.AddWithValue("$acc", accIds[0]);
                    insertLine.Parameters.AddWithValue("$d", 1000.0);
                    insertLine.Parameters.AddWithValue("$c", 0.0);
                    insertLine.ExecuteNonQuery();

                    insertLine.Parameters["$acc"].Value = accIds[1];
                    insertLine.Parameters["$d"].Value = 0.0;
                    insertLine.Parameters["$c"].Value = 1000.0;
                    insertLine.ExecuteNonQuery();
                }
            }
        }

        tx2.Commit();
    }

    // Ensure we have some invoices and payments seeded if none exist
    cmd.CommandText = "SELECT COUNT(1) FROM Invoices;";
    var invoicesCount = 0;
    try { invoicesCount = Convert.ToInt32(cmd.ExecuteScalar()); } catch { invoicesCount = 0; }
    if (invoicesCount == 0)
    {
        Console.WriteLine("Seeding Invoices, InvoiceLines and Payments...");
        using var tx3 = conn.BeginTransaction();
        var getIds3 = conn.CreateCommand();
        getIds3.CommandText = "SELECT Id FROM Companies ORDER BY Id;";
        var ids3 = new System.Collections.Generic.List<long>();
        using (var rdr3 = getIds3.ExecuteReader()) { while (rdr3.Read()) ids3.Add(rdr3.GetInt64(0)); }

        if (ids3.Count >= 1)
        {
            // pick first client
            var clientCmd = conn.CreateCommand();
            clientCmd.CommandText = "SELECT Id FROM Clients WHERE CompanyId = $c ORDER BY Id LIMIT 1;";
            clientCmd.Parameters.AddWithValue("$c", ids3[0]);
            var clientObj = clientCmd.ExecuteScalar();
            if (clientObj != null)
            {
                var clientId = Convert.ToInt64(clientObj);
                // create an invoice
                var insInv = conn.CreateCommand();
                insInv.CommandText = "INSERT INTO Invoices (CompanyId, ClientId, Date, Total, Status) VALUES ($c,$cl,$d,$t,$s);";
                insInv.Parameters.AddWithValue("$c", ids3[0]);
                insInv.Parameters.AddWithValue("$cl", clientId);
                insInv.Parameters.AddWithValue("$d", DateTime.UtcNow.AddDays(-10).ToString("o"));
                insInv.Parameters.AddWithValue("$t", 800.0);
                insInv.Parameters.AddWithValue("$s", "Unpaid");
                insInv.ExecuteNonQuery();

                var invIdCmd = conn.CreateCommand();
                invIdCmd.CommandText = "SELECT Id FROM Invoices WHERE CompanyId = $c ORDER BY Id DESC LIMIT 1;";
                invIdCmd.Parameters.AddWithValue("$c", ids3[0]);
                var invId = Convert.ToInt64(invIdCmd.ExecuteScalar());

                // find accounts for company
                var accs = conn.CreateCommand();
                accs.CommandText = "SELECT Id, Code FROM Accounts WHERE CompanyId = $c ORDER BY Id;";
                accs.Parameters.AddWithValue("$c", ids3[0]);
                var companyAccIds = new System.Collections.Generic.Dictionary<string, long>();
                using (var r = accs.ExecuteReader()) { while (r.Read()) companyAccIds[r.GetString(1)] = r.GetInt64(0); }

                // add invoice line
                var insLine = conn.CreateCommand();
                insLine.CommandText = "INSERT INTO InvoiceLines (InvoiceId, AccountId, Description, Quantity, UnitAmount, LineTotal) VALUES ($inv,$acc,$desc,$q,$u,$lt);";
                insLine.Parameters.AddWithValue("$inv", invId);
                if (companyAccIds.TryGetValue("4000", out var salesAcc))
                {
                    insLine.Parameters.AddWithValue("$acc", salesAcc);
                }
                else
                {
                    // fallback to any account
                    var anyAccCmd = conn.CreateCommand(); anyAccCmd.CommandText = "SELECT Id FROM Accounts WHERE CompanyId = $c LIMIT 1;"; anyAccCmd.Parameters.AddWithValue("$c", ids3[0]); var anyAccObj = anyAccCmd.ExecuteScalar(); insLine.Parameters.AddWithValue("$acc", anyAccObj ?? 0);
                }
                insLine.Parameters.AddWithValue("$desc", "Website work");
                insLine.Parameters.AddWithValue("$q", 1);
                insLine.Parameters.AddWithValue("$u", 800.0);
                insLine.Parameters.AddWithValue("$lt", 800.0);
                insLine.ExecuteNonQuery();

                // post a journal entry for the invoice
                if (companyAccIds.TryGetValue("1010", out var arAcc) && companyAccIds.TryGetValue("4000", out var salesAcc2))
                {
                    var je = conn.CreateCommand();
                    je.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description) VALUES ($c,$d,$desc);";
                    je.Parameters.AddWithValue("$c", ids3[0]);
                    je.Parameters.AddWithValue("$d", DateTime.UtcNow.AddDays(-10).ToString("o"));
                    je.Parameters.AddWithValue("$desc", "Invoice posted (auto)");
                    je.ExecuteNonQuery();

                    var jeIdCmd = conn.CreateCommand(); jeIdCmd.CommandText = "SELECT Id FROM JournalEntries WHERE CompanyId = $c ORDER BY Id DESC LIMIT 1;"; jeIdCmd.Parameters.AddWithValue("$c", ids3[0]); var jeId = Convert.ToInt64(jeIdCmd.ExecuteScalar());

                    var jl = conn.CreateCommand(); jl.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Debit, Credit) VALUES ($je,$acc,$d,$c);";
                    jl.Parameters.AddWithValue("$je", jeId); jl.Parameters.AddWithValue("$acc", arAcc); jl.Parameters.AddWithValue("$d", 800.0); jl.Parameters.AddWithValue("$c", 0.0); jl.ExecuteNonQuery();
                    jl.Parameters["$acc"].Value = salesAcc2; jl.Parameters["$d"].Value = 0.0; jl.Parameters["$c"].Value = 800.0; jl.ExecuteNonQuery();
                }

                // seed a payment (partial)
                var pay = conn.CreateCommand(); pay.CommandText = "INSERT INTO Payments (CompanyId, InvoiceId, Date, Amount, Method) VALUES ($c,$inv,$d,$amt,$m);";
                pay.Parameters.AddWithValue("$c", ids3[0]); pay.Parameters.AddWithValue("$inv", invId); pay.Parameters.AddWithValue("$d", DateTime.UtcNow.AddDays(-3).ToString("o")); pay.Parameters.AddWithValue("$amt", 300.0); pay.Parameters.AddWithValue("$m", "Card"); pay.ExecuteNonQuery();

                // payment JE: debit Cash, credit AR
                if (companyAccIds.TryGetValue("1000", out var cashAcc) && companyAccIds.TryGetValue("1010", out var arAcc2))
                {
                    var pje = conn.CreateCommand(); pje.CommandText = "INSERT INTO JournalEntries (CompanyId, Date, Description) VALUES ($c,$d,$desc);"; pje.Parameters.AddWithValue("$c", ids3[0]); pje.Parameters.AddWithValue("$d", DateTime.UtcNow.AddDays(-3).ToString("o")); pje.Parameters.AddWithValue("$desc", "Payment received"); pje.ExecuteNonQuery();
                    var pjeIdCmd = conn.CreateCommand(); pjeIdCmd.CommandText = "SELECT Id FROM JournalEntries WHERE CompanyId = $c ORDER BY Id DESC LIMIT 1;"; pjeIdCmd.Parameters.AddWithValue("$c", ids3[0]); var pjeId = Convert.ToInt64(pjeIdCmd.ExecuteScalar());
                    var pl = conn.CreateCommand(); pl.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Debit, Credit) VALUES ($je,$acc,$d,$c);"; pl.Parameters.AddWithValue("$je", pjeId); pl.Parameters.AddWithValue("$acc", cashAcc); pl.Parameters.AddWithValue("$d", 300.0); pl.Parameters.AddWithValue("$c", 0.0); pl.ExecuteNonQuery();
                    pl.Parameters["$acc"].Value = arAcc2; pl.Parameters["$d"].Value = 0.0; pl.Parameters["$c"].Value = 300.0; pl.ExecuteNonQuery();
                }
            }
        }

        tx3.Commit();
    }

    // Print tables
    Console.WriteLine("\nTables and counts:");
    var listTables = conn.CreateCommand();
    listTables.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";
    using (var rdr = listTables.ExecuteReader())
    {
        while (rdr.Read())
        {
            var t = rdr.GetString(0);
            var ccmd = conn.CreateCommand();
            ccmd.CommandText = $"SELECT COUNT(1) FROM \"{t}\";";
            var cnt = Convert.ToInt32(ccmd.ExecuteScalar());
            Console.WriteLine($" - {t}: {cnt}");
        }
    }

    Console.WriteLine("\nSample rows:");
    var q = conn.CreateCommand();
    q.CommandText = "SELECT Id, Name, Owner, BusinessType FROM Companies ORDER BY Id;";
    using (var rdr = q.ExecuteReader())
    {
        while (rdr.Read())
        {
            var owner = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2);
            var type = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3);
            Console.WriteLine($"Company {rdr.GetInt64(0)}: {rdr.GetString(1)} (Owner: {owner}) Type: {type}");
        }
    }

    var qc = conn.CreateCommand();
    qc.CommandText = "SELECT Id, CompanyId, Name FROM Clients ORDER BY Id;";
    using (var rdr = qc.ExecuteReader())
    {
        while (rdr.Read())
        {
            Console.WriteLine($"Client {rdr.GetInt64(0)}: {rdr.GetString(2)} (CompanyId: { (rdr.IsDBNull(1) ? "NULL" : rdr.GetInt64(1).ToString()) })");
        }
    }

    conn.Close();
}

Console.WriteLine("\nDone.");
