using System.Windows;
using System.Windows.Controls;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class CompaniesView : UserControl
    {
        public CompaniesView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? mw.CompaniesVM : null;
        }

        private void AddCompany_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CompaniesViewModel vm && NewCompanyNameBox.Text.Trim() != "")
            {
                vm.AddCompany(NewCompanyNameBox.Text.Trim());
                NewCompanyNameBox.Text = string.Empty;
            }
        }

        private void RemoveCompany_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CompaniesViewModel vm)
            {
                vm.RemoveSelectedCompany();
            }
        }
    }
}
