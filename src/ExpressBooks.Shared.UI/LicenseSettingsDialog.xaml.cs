using System.Windows;

namespace ExpressBooks.Shared.UI
{
    public partial class LicenseSettingsDialog : Window
    {
        public LicenseSettingsDialog()
        {
            InitializeComponent();
        }

        private void OnActivateClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        // Compatibility handlers for different XAML event names across projects
        private void OnUpgradeOrAdd(object sender, RoutedEventArgs e)
        {
            // treat as activate for now
            OnActivateClick(sender, e);
        }

        private void OnRevoke(object sender, RoutedEventArgs e)
        {
            // placeholder: close dialog
            DialogResult = false;
            Close();
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
