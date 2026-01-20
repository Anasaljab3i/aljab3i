using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Input;
using System.Text;
using System.IO;
using System.Reflection;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class AuditLogViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<AuditLogEntry> AllEntries { get; } = new()
        {
            new AuditLogEntry { Timestamp = DateTime.Now.AddMinutes(-10), User = "John Doe", Action = "Added Client", Details = "Acme Corp" },
            new AuditLogEntry { Timestamp = DateTime.Now.AddMinutes(-8), User = "Alice Smith", Action = "Edited Account", Details = "Checking Account" },
            new AuditLogEntry { Timestamp = DateTime.Now.AddMinutes(-5), User = "Bob Brown", Action = "Deleted Transaction", Details = "Invoice Payment" }
        };

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (_searchText == value) return;
                _searchText = value; OnPropertyChanged(); StartDebounce();
            }
        }

        public ICollectionView FilteredView { get; }

        private readonly SynchronizationContext? _syncContext = SynchronizationContext.Current;
        private CancellationTokenSource? _cts;

        public ICommand ClearFilterCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand LoadFromDbCommand { get; }

        public AuditLogViewModel()
        {
            FilteredView = CollectionViewSource.GetDefaultView(AllEntries);
            FilteredView.Filter = FilterPredicate;

            ClearFilterCommand = new RelayCommand(() => { SearchText = string.Empty; });
            var exportCmd = new RelayCommand(() => ExportCsv(), () => AllEntries.Any());
            ExportCommand = exportCmd;
            // Raise CanExecuteChanged when entries change
            AllEntries.CollectionChanged += (s, e) => exportCmd.RaiseCanExecuteChanged();
            LoadFromDbCommand = new RelayCommand(async () => await LoadFromDatabaseAsync());
        }

        private bool FilterPredicate(object? o)
        {
            if (o is not AuditLogEntry e) return false;
            if (string.IsNullOrWhiteSpace(SearchText)) return true;
            var s = SearchText.Trim();
            return (e.User?.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (e.Action?.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) ||
                   (e.Details?.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private void StartDebounce()
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            _ = DebounceFilterAsync(_cts.Token);
        }

        private async Task DebounceFilterAsync(CancellationToken ct)
        {
            try
            {
                await Task.Delay(300, ct);
                if (ct.IsCancellationRequested) return;
                if (_syncContext != null)
                    _syncContext.Post(_ => FilteredView.Refresh(), null);
                else
                    FilteredView.Refresh();
            }
            catch (TaskCanceledException) { }
        }

        private void ExportCsv()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Timestamp,User,Action,Details");
                foreach (AuditLogEntry e in AllEntries)
                {
                    sb.AppendLine($"\"{e.Timestamp:O}\",\"{e.User}\",\"{e.Action}\",\"{e.Details}\"");
                }
                // Allow tests to override export path via env var to avoid writing to Desktop during CI/tests.
                var overridePath = Environment.GetEnvironmentVariable("EXPRESSBOOKS_AUDITLOG_EXPORT_PATH");
                var path = !string.IsNullOrWhiteSpace(overridePath)
                    ? overridePath
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "auditlog_export.csv");
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        /// <summary>
        /// Best-effort: attempt to load entries from the current company DB if Microsoft.Data.Sqlite is available.
        /// This method uses reflection so the ViewModel doesn't hard-depend on the provider package.
        /// </summary>
        public async Task LoadFromDatabaseAsync()
        {
            string? dbPath = null;
            // Try to locate CompanyContext via loaded assemblies (avoid hard dependency)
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
                dbPath = prop?.GetValue(null) as string;
            }
            if (string.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath)) return;

            var sqliteConnType = Type.GetType("Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite");
            if (sqliteConnType == null) return; // provider not available

            await Task.Run(() =>
            {
                try
                {
                    var rawConn = Activator.CreateInstance(sqliteConnType, new object[] { $"Data Source={dbPath}" });
                    var open = sqliteConnType.GetMethod("Open");
                    if (rawConn is IDisposable connDisposable)
                    {
                        using (connDisposable)
                        {
                            open?.Invoke(connDisposable, null);
                            var cmdType = Type.GetType("Microsoft.Data.Sqlite.SqliteCommand, Microsoft.Data.Sqlite");
                            if (cmdType == null) return;
                            var cmd = Activator.CreateInstance(cmdType, new object[] { "SELECT Timestamp, [User], Action, Details FROM AuditLog ORDER BY Timestamp DESC", connDisposable });
                            var executeReader = cmdType.GetMethod("ExecuteReader", new Type[0]);
                            var rawReader = executeReader?.Invoke(cmd, null);
                            if (rawReader is IDisposable disposable)
                            {
                                using (disposable)
                                {
                                    var rdrType = disposable.GetType();
                                    var readMethod = rdrType.GetMethod("Read");
                                    var getOrdinal = rdrType.GetMethod("GetOrdinal");
                                    var getString = rdrType.GetMethod("GetString", new[] { typeof(int) });
                                    var getDateTime = rdrType.GetMethod("GetDateTime", new[] { typeof(int) });
                                    while ((bool)(readMethod?.Invoke(disposable, null) ?? false))
                                    {
                                        int tsIdx = (int)(getOrdinal?.Invoke(disposable, new object[] { "Timestamp" }) ?? -1);
                                        int userIdx = (int)(getOrdinal?.Invoke(disposable, new object[] { "User" }) ?? -1);
                                        int actionIdx = (int)(getOrdinal?.Invoke(disposable, new object[] { "Action" }) ?? -1);
                                        int detailsIdx = (int)(getOrdinal?.Invoke(disposable, new object[] { "Details" }) ?? -1);
                                        DateTime ts = DateTime.MinValue;
                                        if (tsIdx >= 0)
                                        {
                                            try
                                            {
                                                var dtObj = getDateTime?.Invoke(disposable, new object[] { tsIdx });
                                                if (dtObj is DateTime dt) ts = dt;
                                                else
                                                {
                                                    var s = getString?.Invoke(disposable, new object[] { tsIdx }) as string;
                                                    if (!string.IsNullOrEmpty(s) && DateTime.TryParse(s, out var parsed)) ts = parsed;
                                                }
                                            }
                                            catch
                                            {
                                                var s = getString?.Invoke(disposable, new object[] { tsIdx }) as string;
                                                if (!string.IsNullOrEmpty(s) && DateTime.TryParse(s, out var parsed)) ts = parsed;
                                            }
                                        }
                                        string user = userIdx >= 0 ? (string)(getString?.Invoke(disposable, new object[] { userIdx }) ?? string.Empty) : string.Empty;
                                        string action = actionIdx >= 0 ? (string)(getString?.Invoke(disposable, new object[] { actionIdx }) ?? string.Empty) : string.Empty;
                                        string details = detailsIdx >= 0 ? (string)(getString?.Invoke(disposable, new object[] { detailsIdx }) ?? string.Empty) : string.Empty;
                                        var entry = new AuditLogEntry { Timestamp = ts, User = user, Action = action, Details = details };
                                        _syncContext?.Post(_ => AllEntries.Add(entry), null);
                                    }
                                }
                            }
                        }
                    }
                }
                catch { }
            });
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    // Simple RelayCommand implementation used by the ViewModel to avoid external MVVM deps.
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public event EventHandler? CanExecuteChanged;

        public void Execute(object? parameter) => _execute();

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    public class AuditLogEntry
    {
        public DateTime Timestamp { get; set; }
        public string User { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
    }
}
