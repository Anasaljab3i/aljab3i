using System.Windows;
using System.Windows.Controls;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class InvitationsView : UserControl
    {
        public InvitationsView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? new InvitationsViewModel() : null;
        }

        private void SendInvitation_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is InvitationsViewModel vm)
            {
                var email = InviteEmailBox.Text.Trim();
                var role = (InviteRoleCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Client";
                if (string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show("Please enter an email address.", "Send Invitation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                vm.SendInvitation(email, role);
                InviteEmailBox.Text = "";
                InviteRoleCombo.SelectedIndex = -1;
            }
        }
    }
}
