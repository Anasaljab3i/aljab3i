using System.Windows;

namespace ExpressBooks.AccountantApp
{
    /// <summary>
    /// Dialog for creating a new company.
    /// </summary>
    public partial class CreateCompanyDialog_Old : Window
    {
        // Legacy stub: XAML controls removed, keep API safe for callers
        public string CompanyName => string.Empty;

        public CreateCompanyDialog_Old()
        {
        }

        private void OnOk_Old(object sender, RoutedEventArgs e) { }
        private void OnCancel_Old(object sender, RoutedEventArgs e) { }
    }
}
