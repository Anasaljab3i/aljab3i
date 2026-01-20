using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        private string _userName = "John Doe";
        public string UserName
        {
            get => _userName;
            set { _userName = value; OnPropertyChanged(); }
        }

        private string _email = "john@firm.com";
        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); }
        }

        private string _licenseKey = "TRIAL-1234-5678";
        public string LicenseKey
        {
            get => _licenseKey;
            set { _licenseKey = value; OnPropertyChanged(); }
        }

        private string _theme = "Light";
        public string Theme
        {
            get => _theme;
            set { _theme = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
