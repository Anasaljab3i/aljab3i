using System.Windows;
using System.Windows.Controls;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class AuditLogView : UserControl
    {
        public AuditLogView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? new AuditLogViewModel() : null;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (DataContext is AuditLogViewModel vm && sender is TextBox tb)
            {
                vm.SearchText = tb.Text;
            }
        }
    }
}
