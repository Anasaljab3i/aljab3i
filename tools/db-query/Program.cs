using System;
using System.IO;
using Microsoft.Data.Sqlite;

class Program
{
    static int Main()
    {
        var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".."));
        var dbPath = Path.Combine(root, "expressbooks-dev.db");
        if (!File.Exists(dbPath)) { Console.WriteLine("DB not found: " + dbPath); return 2; }
        Console.WriteLine("DB: " + dbPath);
        var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        using var conn = new SqliteConnection(cs);
        conn.Open();

        void Print(string q)
        {
            var cmd = conn.CreateCommand(); cmd.CommandText = q;
            using var rdr = cmd.ExecuteReader();
            var cols = new System.Collections.Generic.List<string>();
            for (int i = 0; i < rdr.FieldCount; i++) cols.Add(rdr.GetName(i));
            Console.WriteLine(string.Join(" | ", cols));
            while (rdr.Read())
            {
                var vals = new object?[rdr.FieldCount];
                for (int i = 0; i < rdr.FieldCount; i++) vals[i] = rdr.IsDBNull(i) ? "NULL" : rdr.GetValue(i);
                Console.WriteLine(string.Join(" | ", vals));
            }
        }

        Console.WriteLine("\n--- BankAccounts ---");
        try { Print("SELECT Id, Name, AccountNumber FROM BankAccounts ORDER BY Id;"); } catch (Exception ex) { Console.WriteLine("Query failed: " + ex.Message); }

        Console.WriteLine("\n--- BankFeed (latest 50) ---");
        try { Print("SELECT Id, BankAccountId, Date, Description, Party, \"Out\", \"In\", Deleted, Posted FROM BankFeed ORDER BY Id DESC LIMIT 50;"); } catch (Exception ex) { Console.WriteLine("Query failed: " + ex.Message); }

        return 0;
    }
}
