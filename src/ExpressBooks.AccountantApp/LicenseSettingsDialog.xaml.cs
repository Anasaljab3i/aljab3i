using System.Windows;

namespace ExpressBooks.AccountantApp
{
    public partial class LicenseSettingsDialog : Window
    {
        public LicenseSettingsDialog()
        {
            InitializeComponent();
        }

        private void OnUpgradeOrAdd(object sender, RoutedEventArgs e)
        {
            // Placeholder: invoke upgrade flow or open purchase dialog
            MessageBox.Show("Upgrade/Add payroll clicked.", "License", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnRevoke(object sender, RoutedEventArgs e)
        {
            // Placeholder: perform revoke logic
            MessageBox.Show("Revoke clicked.", "License", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
