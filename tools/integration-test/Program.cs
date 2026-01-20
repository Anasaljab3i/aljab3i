using System;
using System.IO;
using Microsoft.Data.Sqlite;

class Program
{
    static int Main(string[] args)
    {
        var id = args.Length > 0 ? args[0] : "sampleco2";
        var root = Directory.GetCurrentDirectory();
        var dir = Path.Combine(root, "companies");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, id + ".db");
        var full = Path.GetFullPath(file);
        Console.WriteLine($"Integration test: company DB: {full}");
            try
            {
                var csb = new SqliteConnectionStringBuilder { DataSource = full };
                using var conn = new SqliteConnection(csb.ToString());
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Accounts (Id INTEGER PRIMARY KEY, Code TEXT, Name TEXT);
CREATE TABLE IF NOT EXISTS BankRules (Id INTEGER PRIMARY KEY, Pattern TEXT, AccountId INTEGER);
";
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "INSERT INTO Accounts (Code, Name) VALUES ($c, $n);";
                    cmd.Parameters.AddWithValue("$c", "1000");
                    cmd.Parameters.AddWithValue("$n", "Cash");
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "INSERT INTO BankRules (Pattern, AccountId) VALUES ($p, last_insert_rowid());";
                    cmd.Parameters.AddWithValue("$p", "Salary");
                    cmd.ExecuteNonQuery();
                    tx.Commit();
                }

                using var rcmd = conn.CreateCommand();
                rcmd.CommandText = "SELECT Id, Code, Name FROM Accounts;";
                using var rdr = rcmd.ExecuteReader();
                while (rdr.Read())
                {
                    Console.WriteLine($"Account: Id={rdr.GetInt64(0)} Code={rdr.GetString(1)} Name={rdr.GetString(2)}");
                }

                // create a sample CSV file
                var csvPath = Path.Combine(Path.GetTempPath(), "sample_import.csv");
                File.WriteAllText(csvPath, "Date,Type,Check,Description,Party,Out,In,BankAccount\n01/05/2026,Payment,,Salary Payment,ACME,100.00,,Main Bank\n");
                Console.WriteLine($"Wrote sample CSV: {csvPath}");

                // load ExpressBooks.AccountantApp assembly and call BankImportHelpers via reflection
                string asmPath = null;
                // search upward for the built ExpressBooks.AccountantApp.dll
                var searchRoot = root;
                for (int i = 0; i < 6 && !string.IsNullOrEmpty(searchRoot); i++)
                {
                    var candDebug = Path.GetFullPath(Path.Combine(searchRoot, "src", "ExpressBooks.AccountantApp", "bin", "Debug", "net8.0-windows", "ExpressBooks.AccountantApp.dll"));
                    var candRel = Path.GetFullPath(Path.Combine(searchRoot, "src", "ExpressBooks.AccountantApp", "bin", "Release", "net8.0-windows", "ExpressBooks.AccountantApp.dll"));
                    if (File.Exists(candDebug)) { asmPath = candDebug; break; }
                    if (File.Exists(candRel)) { asmPath = candRel; break; }
                    var parent = Path.GetFullPath(Path.Combine(searchRoot, ".."));
                    if (parent == searchRoot) break;
                    searchRoot = parent;
                }
                if (asmPath == null) throw new Exception("Cannot find ExpressBooks.AccountantApp assembly. Build the solution first.");
                var asm = System.Reflection.Assembly.LoadFrom(asmPath);
                var helperType = asm.GetType("ExpressBooks.AccountantApp.Views.BankImportHelpers");
                if (helperType == null) throw new Exception("BankImportHelpers type not found in app assembly.");

                var parseCsv = helperType.GetMethod("ParseCsvLine", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var findRule = helperType.GetMethod("FindRuleAccountId", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var genLines = helperType.GetMethod("GenerateJournalLinesForFeed", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (parseCsv == null || findRule == null || genLines == null) throw new Exception("Required helper methods missing.");

                // read CSV and parse lines
                var fileLines = File.ReadAllLines(csvPath);
                foreach (var ln in fileLines.Skip(1))
                {
                    var partsObj = parseCsv.Invoke(null, new object[] { ln });
                    var parts = partsObj as System.Collections.IEnumerable;
                    var list = new System.Collections.Generic.List<string>();
                    foreach (var p in parts) list.Add((p ?? string.Empty).ToString());
                    if (list.Count < 8) continue;
                    var date = list[0]; var desc = list[3]; var party = list[4]; var outv = list[5]; var inv = list[6];

                    // call FindRuleAccountId
                    var t = desc + " " + party;
                    var acctIdObj = findRule.Invoke(null, new object[] { conn, t });
                    Console.WriteLine($"FindRuleAccountId('{t}') => {acctIdObj}");

                    // build a dynamic feed row (ExpandoObject) for GenerateJournalLinesForFeed
                    dynamic feed = new System.Dynamic.ExpandoObject();
                    feed.Id = 1L; feed.Date = date; feed.Description = desc; feed.Party = party;
                    if (!double.TryParse(outv, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var outd)) outd = 0.0;
                    if (!double.TryParse(inv, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var ind)) ind = 0.0;
                    feed.Out = outd; feed.In = ind;
                    var linesObj = genLines.Invoke(null, new object[] { feed, acctIdObj ?? 0L, 9999L });
                    // linesObj is a List<(long,string,double,double)> from other assembly; iterate via IEnumerable
                    var enumLines = linesObj as System.Collections.IEnumerable;
                    if (enumLines != null)
                    {
                        foreach (var item in enumLines)
                        {
                            var vals = item.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                            if (vals.Length > 0)
                            {
                                // tuple-like fields: Item1..Item4 or named fields
                                var props = item.GetType().GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                                Console.Write("Journal line: ");
                                foreach (var f in props) Console.Write($"{f.GetValue(item)} ");
                                Console.WriteLine();
                            }
                        }
                    }

                }

                conn.Close();
                Console.WriteLine("Integration test complete.");
                return 0;
            }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed: {ex}");
            return 2;
        }
    }
}
