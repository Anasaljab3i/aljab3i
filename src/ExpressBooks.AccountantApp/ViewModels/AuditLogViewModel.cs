using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;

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
            set { _searchText = value; OnPropertyChanged(); FilterEntries(); }
        }

        public ObservableCollection<AuditLogEntry> FilteredEntries { get; } = new();

        public AuditLogViewModel()
        {
            FilterEntries();
        }

        private void FilterEntries()
        {
            FilteredEntries.Clear();
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? AllEntries
                : new ObservableCollection<AuditLogEntry>(AllEntries.Where(e =>
                    (e.User?.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (e.Action?.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (e.Details?.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0)));
            foreach (var entry in filtered) FilteredEntries.Add(entry);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class AuditLogEntry
    {
        public DateTime Timestamp { get; set; }
        public string User { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
    }
}
