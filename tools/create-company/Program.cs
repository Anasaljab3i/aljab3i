using System;
using System.IO;
using Microsoft.Data.Sqlite;

class Program
{
    static int Main(string[] args)
    {
        var id = args.Length > 0 ? args[0] : "sampleco";
        var root = Directory.GetCurrentDirectory();
        var dir = Path.Combine(root, "companies");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, id + ".db");
        var full = Path.GetFullPath(file);
        Console.WriteLine($"Creating company DB: {full}");
        try
        {
            var csb = new SqliteConnectionStringBuilder { DataSource = full };
            using var conn = new SqliteConnection(csb.ToString());
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Accounts (Id INTEGER PRIMARY KEY, Code TEXT, Name TEXT);
CREATE TABLE IF NOT EXISTS BankFeed (Id INTEGER PRIMARY KEY, Date TEXT, Description TEXT, Party TEXT, CategoryAccountId INTEGER);
";
            cmd.ExecuteNonQuery();
            conn.Close();
            Console.WriteLine("Done.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed: {ex}");
            return 2;
        }
    }
}
