using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{

    public class ClientsViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<ClientInfo> Clients { get; } = new()
        {
            new ClientInfo { Name = "Acme Corp", Contact = "John Doe", Email = "john@acme.com" },
            new ClientInfo { Name = "Beta LLC", Contact = "Jane Smith", Email = "jane@beta.com" },
            new ClientInfo { Name = "Gamma Inc", Contact = "Bob Brown", Email = "bob@gamma.com" }
        };

        private ClientInfo? _selectedClient;
        public ClientInfo? SelectedClient
        {
            get => _selectedClient;
            set { _selectedClient = value; OnPropertyChanged(); }
        }


        public void AddClient(string name, string contact, string email)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(contact) || string.IsNullOrWhiteSpace(email)) return;
            Clients.Add(new ClientInfo { Name = name, Contact = contact, Email = email });
        }

        public void RemoveSelectedClient()
        {
            if (SelectedClient != null && Clients.Contains(SelectedClient))
                Clients.Remove(SelectedClient);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class ClientInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Contact { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
