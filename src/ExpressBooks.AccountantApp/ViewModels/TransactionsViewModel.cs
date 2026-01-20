using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class TransactionsViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<TransactionInfo> Transactions { get; } = new()
        {
            new TransactionInfo { Id = Guid.NewGuid().ToString()[..8], Description = "Invoice Payment", Date = DateTime.Today.AddDays(-2), Amount = 500.00, Type = "Payment" },
            new TransactionInfo { Id = Guid.NewGuid().ToString()[..8], Description = "Bank Deposit", Date = DateTime.Today.AddDays(-5), Amount = 1200.00, Type = "Deposit" },
            new TransactionInfo { Id = Guid.NewGuid().ToString()[..8], Description = "Journal Entry", Date = DateTime.Today.AddDays(-10), Amount = -300.00, Type = "Journal Entry" }
        };

        public void AddTransaction(string description, double amount, string type)
        {
            Transactions.Add(new TransactionInfo
            {
                Id = Guid.NewGuid().ToString()[..8],
                Description = description,
                Date = DateTime.Today,
                Amount = amount,
                Type = type
            });
        }

        public void RemoveTransaction(TransactionInfo txn)
        {
            if (Transactions.Contains(txn))
                Transactions.Remove(txn);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class TransactionInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public double Amount { get; set; }
        public string Type { get; set; } = string.Empty;
    }
}
