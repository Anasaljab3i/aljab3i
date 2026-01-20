using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using ExpressBooks.AccountantApp.ViewModels;
using System.IO;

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


























            public void ExportCommand_CanExecuteAndCreatesFile_TempPath()






                var temp = Path.Combine(Path.GetTempPath(), $"auditlog_export_{Guid.NewGuid():N}.csv");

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




}    }        }            Assert.Equal(before, vm.AllEntries.Count);            await vm.LoadFromDatabaseAsync(); // should not throw even if sqlite provider missing            var before = vm.AllEntries.Count;            var vm = new AuditLogViewModel();        {        public async Task LoadFromDatabaseAsync_NoProvider_NoThrow()
n        [Fact]        }            }                try { if (File.Exists(path)) File.Delete(path); } catch { }            {            finally            }                // If file exists, remove it. We assert no exception occurred.                Task.Delay(200).Wait();                // file may be created; allow some time                vm.ExportCommand.Execute(null);                if (File.Exists(path)) File.Delete(path);            {            try            var path = Path.Combine(desktop, "auditlog_export.csv");            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);            // Execute — this writes to Desktop; ensure it does not throw and try to cleanup if file created
n            Assert.True(vm.ExportCommand.CanExecute(null));            vm.AllEntries.Add(new AuditLogEntry { User = "U", Action = "A", Details = "D", Timestamp = DateTime.UtcNow });            vm.AllEntries.Clear();            var vm = new AuditLogViewModel();        {        public void ExportCommand_CanExecuteAndCreatesFile()
n        [Fact]        }            Assert.Equal(string.Empty, vm.SearchText);            await Task.Delay(50);            vm.ClearFilterCommand.Execute(null);            Assert.False(string.IsNullOrEmpty(vm.SearchText));            vm.SearchText = "something";            var vm = new AuditLogViewModel();        {        public async Task ClearFilterCommand_ClearsSearchText()
n        [Fact]        }            Assert.False(notFound);            var notFound = vm.FilteredView.Cast<AuditLogEntry>().Any(e => e.User == "Alice");            Assert.True(found);
n            var found = vm.FilteredView.Cast<AuditLogEntry>().Any(e => e.User == "John");            await Task.Delay(400); // longer than debounce intervaln            vm.SearchText = "John";