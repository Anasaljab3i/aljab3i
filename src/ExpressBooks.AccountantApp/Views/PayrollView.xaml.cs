using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class PayrollView : UserControl
    {
        public PayrollView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? mw.PayrollVM : null;
        }

        private void RemoveEmployee_ContextMenu_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ExpressBooks.AccountantApp.ViewModels.PayrollViewModel vm)
            {
                if (sender is System.Windows.FrameworkElement fe && fe.DataContext is ExpressBooks.AccountantApp.ViewModels.EmployeeInfo emp)
                {
                    if (vm.Employees.Contains(emp))
                        vm.Employees.Remove(emp);
                }
            }
        }
    }
}
