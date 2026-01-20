using System.Windows;
using System.Windows.Controls;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class ClientsView : UserControl
    {
        public ClientsView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? mw.ClientsVM : null;
        }


        private void AddClient_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ClientsViewModel vm)
            {
                var name = NewClientNameBox.Text.Trim();
                var contact = NewClientContactBox.Text.Trim();
                var email = NewClientEmailBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(contact) || string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show("Please enter name, contact, and email.", "Add Client", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                vm.AddClient(name, contact, email);
                NewClientNameBox.Text = "";
                NewClientContactBox.Text = "";
                NewClientEmailBox.Text = "";
            }
        }


        private void RemoveClient_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ClientsViewModel vm)
            {
                vm.RemoveSelectedClient();
            }
        }

        private void RemoveClient_ContextMenu_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ClientsViewModel vm)
            {
                if (sender is FrameworkElement fe && fe.DataContext is ClientInfo client)
                {
                    vm.SelectedClient = client;
                    vm.RemoveSelectedClient();
                }
            }
        }
    }
}
