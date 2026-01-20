using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Xunit;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Tests
{
    public class AuditLogIntegrationTests
    {
        [Fact]
        public async Task LoadFromDatabaseAsync_LoadsAuditLogRows()
        {
            // Create temp sqlite db
            var dbFile = Path.Combine(Path.GetTempPath(), $"expressbooks_audit_{Guid.NewGuid():N}.db");
            try
            {
                var connString = $"Data Source={dbFile}";
                using (var conn = new SqliteConnection(connString))
                {
                    conn.Open();
                    var cmd = conn.CreateCommand();
                    cmd.CommandText = @"CREATE TABLE AuditLog (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Timestamp TEXT NOT NULL,
                        [User] TEXT,
                        Action TEXT,
                        Details TEXT
                    );";
                    cmd.ExecuteNonQuery();

                    var insert = conn.CreateCommand();
                    insert.CommandText = "INSERT INTO AuditLog (Timestamp, [User], Action, Details) VALUES ($t, $u, $a, $d);";
                    insert.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                    insert.Parameters.AddWithValue("$u", "int_test_user");
                    insert.Parameters.AddWithValue("$a", "TestAction");
                    insert.Parameters.AddWithValue("$d", "Details");
                    insert.ExecuteNonQuery();
                }

                // Ensure ExpressBooks.Shared.UI assembly is loaded so the ViewModel reflection path finds CompanyContext
                var baseDir = AppContext.BaseDirectory;
                var sharedPath = Path.Combine(baseDir, "ExpressBooks.Shared.UI.dll");
                if (File.Exists(sharedPath))
                {
                    try { Assembly.LoadFrom(sharedPath); } catch { }
                }

                // Try to set CompanyContext.CurrentDbPath via reflection (handle different namespaces)
                Type? ctxType = null;
                try
                {
                    ctxType = AppDomain.CurrentDomain.GetAssemblies()
                        .SelectMany(a => {
                            try { return a.GetTypes(); } catch { return Array.Empty<Type>(); }
                        })
                        .FirstOrDefault(t => string.Equals(t.Name, "CompanyContext", StringComparison.Ordinal));
                }
                catch { ctxType = null; }

                if (ctxType != null)
                {
                    var prop = ctxType.GetProperty("CurrentDbPath", BindingFlags.Public | BindingFlags.Static);
                    prop?.SetValue(null, dbFile);
                }

                var vm = new AuditLogViewModel();
                var before = vm.AllEntries.Count;
                await vm.LoadFromDatabaseAsync();

                // At least one new entry should be added (the inserted row)
                Assert.True(vm.AllEntries.Count > before, "Expected entries to be loaded from the database.");
                Assert.Contains(vm.AllEntries, e => e.User?.Contains("int_test_user") == true);
            }
            finally
            {
                try { if (File.Exists(dbFile)) File.Delete(dbFile); } catch { }
            }
        }
    }
}
