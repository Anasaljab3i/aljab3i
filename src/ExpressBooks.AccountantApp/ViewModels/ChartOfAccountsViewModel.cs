using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class ChartOfAccountsViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<AccountInfo> AssetAccounts { get; } = new()
        {
            new AccountInfo { Name = "Checking Account", Code = "1000", Type = "Asset", Balance = 12000.00 },
            new AccountInfo { Name = "Petty Cash", Code = "1010", Type = "Asset", Balance = 500.00 }
        };
        public ObservableCollection<AccountInfo> LiabilityAccounts { get; } = new()
        {
            new AccountInfo { Name = "Credit Card", Code = "2000", Type = "Liability", Balance = -2000.00 },
            new AccountInfo { Name = "Loan Payable", Code = "2100", Type = "Liability", Balance = -5000.00 }
        };
        // Add similar collections for Equity, Income, Expenses as needed

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class AccountInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public double Balance { get; set; }
    }
}
