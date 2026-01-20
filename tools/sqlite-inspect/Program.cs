using Microsoft.Data.Sqlite;
using System;
using System.IO;

var dbPathCandidates = new[]
{
    Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"),
    Path.Combine(Directory.GetCurrentDirectory(), "expressbooks-dev.db"),
    Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "expressbooks-dev.db")
};
string? dbPath = null;
foreach (var p in dbPathCandidates)
{
    var full = Path.GetFullPath(p);
    if (File.Exists(full)) { dbPath = full; break; }
}
if (dbPath == null)
{
    Console.WriteLine("expressbooks-dev.db not found in expected locations.");
    return 1;
}
Console.WriteLine($"Inspecting DB: {dbPath}");
var connString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
using var conn = new SqliteConnection(connString);
conn.Open();

void PrintTable(string name, string query)
{
    Console.WriteLine($"\n=== {name} ===");
    var cmd = conn.CreateCommand();
    cmd.CommandText = query;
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

PrintTable("Companies", "SELECT * FROM Companies ORDER BY Id;");
PrintTable("Clients", "SELECT * FROM Clients ORDER BY Id;");
PrintTable("Accounts", "SELECT * FROM Accounts ORDER BY Id;");
PrintTable("JournalEntries", "SELECT * FROM JournalEntries ORDER BY Id;");
PrintTable("JournalLines", "SELECT * FROM JournalLines ORDER BY Id;");
PrintTable("TaxRates", "SELECT * FROM TaxRates ORDER BY Id;");

conn.Close();
Console.WriteLine("\nDone.");
return 0;