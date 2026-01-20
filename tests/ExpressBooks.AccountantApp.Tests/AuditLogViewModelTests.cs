using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
using Xunit;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Tests
{
    public class AuditLogViewModelTests
    {
        [Fact]
        public async Task DebouncedFilter_AppliesAfterDelay()
        {
            var vm = new AuditLogViewModel();
            vm.AllEntries.Clear();
            vm.AllEntries.Add(new AuditLogEntry { User = "John", Action = "A", Details = "d1", Timestamp = DateTime.Now });
            vm.AllEntries.Add(new AuditLogEntry { User = "Alice", Action = "B", Details = "d2", Timestamp = DateTime.Now });

            vm.SearchText = "John";
            await Task.Delay(400); // longer than debounce interval

            var found = vm.FilteredView.Cast<AuditLogEntry>().Any(e => e.User == "John");
            Assert.True(found);
            var notFound = vm.FilteredView.Cast<AuditLogEntry>().Any(e => e.User == "Alice");
            Assert.False(notFound);
        }

        [Fact]
        public async Task ClearFilterCommand_ClearsSearchText()
        {
            var vm = new AuditLogViewModel();
            vm.SearchText = "something";
            Assert.False(string.IsNullOrEmpty(vm.SearchText));
            vm.ClearFilterCommand.Execute(null);
            await Task.Delay(50);
            Assert.Equal(string.Empty, vm.SearchText);
        }

        [Fact]
        public void ExportCommand_CanExecuteAndCreatesFile_TempPath()
        {
            var vm = new AuditLogViewModel();
            vm.AllEntries.Clear();
            vm.AllEntries.Add(new AuditLogEntry { User = "U", Action = "A", Details = "D", Timestamp = DateTime.UtcNow });

            Assert.True(vm.ExportCommand.CanExecute(null));
            var temp = Path.Combine(Path.GetTempPath(), $"auditlog_export_{Guid.NewGuid():N}.csv");
            try
            {
                Environment.SetEnvironmentVariable("EXPRESSBOOKS_AUDITLOG_EXPORT_PATH", temp);
                if (File.Exists(temp)) File.Delete(temp);
                vm.ExportCommand.Execute(null);
                Task.Delay(200).Wait();
                Assert.True(File.Exists(temp));
            }
            finally
            {
                try { Environment.SetEnvironmentVariable("EXPRESSBOOKS_AUDITLOG_EXPORT_PATH", null); } catch { }
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }

        [Fact]
        public async Task LoadFromDatabaseAsync_NoProvider_NoThrow()
        {
            var vm = new AuditLogViewModel();
            var before = vm.AllEntries.Count;
            // Clear any global CompanyContext.CurrentDbPath to avoid cross-test interference
            try
            {
                var ctxType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Array.Empty<Type>(); } })
                    .FirstOrDefault(t => string.Equals(t.Name, "CompanyContext", StringComparison.Ordinal));
                if (ctxType != null)
                {
                    var prop = ctxType.GetProperty("CurrentDbPath", BindingFlags.Public | BindingFlags.Static);
                    prop?.SetValue(null, null);
                }
            }
            catch { }

            await vm.LoadFromDatabaseAsync(); // should not throw even if sqlite provider missing
            Assert.Equal(before, vm.AllEntries.Count);
        }
    }
}
