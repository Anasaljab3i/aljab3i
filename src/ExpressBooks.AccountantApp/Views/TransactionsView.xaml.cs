using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class TransactionsView : UserControl
    {
        public TransactionsView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? mw.TransactionsVM : null;
        }

        private void AddTransaction_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ExpressBooks.AccountantApp.ViewModels.TransactionsViewModel vm)
            {
                var desc = NewDescriptionBox.Text.Trim();
                var amtText = NewAmountBox.Text.Trim();
                var type = (NewTypeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Journal Entry";
                if (string.IsNullOrWhiteSpace(desc) || string.IsNullOrWhiteSpace(amtText) || !double.TryParse(amtText, out var amt))
                {
                    System.Windows.MessageBox.Show("Please enter a valid description and amount.", "Add Transaction", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return;
                }
                vm.AddTransaction(desc, amt, type);
                NewDescriptionBox.Text = "";
                NewAmountBox.Text = "";
                NewTypeCombo.SelectedIndex = -1;
            }
        }

        private void DeleteTransaction_ContextMenu_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ExpressBooks.AccountantApp.ViewModels.TransactionsViewModel vm)
            {
                if (sender is System.Windows.FrameworkElement fe && fe.DataContext is ExpressBooks.AccountantApp.ViewModels.TransactionInfo txn)
                {
                    vm.RemoveTransaction(txn);
                }
            }
        }
    }
}
