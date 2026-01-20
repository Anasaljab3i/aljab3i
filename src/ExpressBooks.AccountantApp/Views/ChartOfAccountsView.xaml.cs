using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class ChartOfAccountsView : UserControl
    {
        private string _dbPath;

        public ChartOfAccountsView()
        {
            InitializeComponent();
            _dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
            // DataContext will be set from MainWindow or XAML
        }

        // Removed LoadAccounts and AccountsGrid reference; UI now uses ItemsControls for each account type.

        private void OnAddAccount(object sender, System.Windows.RoutedEventArgs e)
        {
            var code = AcctCodeBox.Text.Trim();
            var name = AcctNameBox.Text.Trim();
            var type = (AcctTypeCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Asset";
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO Accounts (CompanyId, Code, Name, Type, Balance) VALUES (1,$code,$name,$type,0);";
                cmd.Parameters.AddWithValue("$code", code);
                cmd.Parameters.AddWithValue("$name", name);
                cmd.Parameters.AddWithValue("$type", type);
                cmd.ExecuteNonQuery();
            }
            catch { }
            AcctCodeBox.Text = ""; AcctNameBox.Text = ""; AcctTypeCombo.SelectedIndex = -1;
            // In new MVVM, would refresh ViewModel collection here
        }
        private void DeleteAccount_ContextMenu_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (DataContext is ExpressBooks.AccountantApp.ViewModels.ChartOfAccountsViewModel vm)
            {
                if (sender is FrameworkElement fe && fe.DataContext is ExpressBooks.AccountantApp.ViewModels.AccountInfo acct)
                {
                    if (vm.AssetAccounts.Contains(acct))
                        vm.AssetAccounts.Remove(acct);
                    else if (vm.LiabilityAccounts.Contains(acct))
                        vm.LiabilityAccounts.Remove(acct);
                    // Add similar logic for Equity, Income, Expenses if implemented
                }
            }
        }
    }
}
