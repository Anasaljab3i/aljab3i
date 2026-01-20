using System.Windows;
using System.Windows.Controls;

namespace ExpressBooks.AccountantApp
{
    /// <summary>
    /// Dialog for onboarding a new company.
    /// </summary>
    public partial class OnboardingDialog : Window
    {
        public string CompanyName => CompanyNameBox.Text.Trim();
        public string OwnerName => OwnerNameBox.Text.Trim();
        public string BusinessType => (BusinessTypeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? string.Empty;
        public string OtherDetails => OtherDetailsBox.Text.Trim();

        public OnboardingDialog()
        {
            InitializeComponent();
        }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(CompanyName) || string.IsNullOrWhiteSpace(OwnerName) || string.IsNullOrWhiteSpace(BusinessType))
            {
                _ = MessageBox.Show("Please fill in all required fields.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            DialogResult = true;
            Close();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
