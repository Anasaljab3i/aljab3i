using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class PayrollViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<EmployeeInfo> Employees { get; } = new()
        {
            new EmployeeInfo { Name = "Alice Smith", Position = "Bookkeeper", LastPay = DateTime.Today.AddDays(-14) },
            new EmployeeInfo { Name = "Bob Jones", Position = "Payroll Clerk", LastPay = DateTime.Today.AddDays(-14) },
            new EmployeeInfo { Name = "Carol Lee", Position = "Manager", LastPay = DateTime.Today.AddDays(-14) }
        };
        public DateTime NextPayRun { get; set; } = DateTime.Today.AddDays(7);

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class EmployeeInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public DateTime LastPay { get; set; }
    }
}
