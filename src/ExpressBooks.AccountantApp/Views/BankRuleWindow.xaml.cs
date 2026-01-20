using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class BankRuleWindow : Window
    {
        public BankRuleWindow()
        {
            InitializeComponent();
        }

        public string Pattern { get; private set; } = string.Empty;
        public long AccountId { get; private set; } = 0;

        public BankRuleWindow(string sample)
        {
            InitializeComponent();
            PatternBox.Text = sample ?? string.Empty;
            LoadAccounts();
        }

        private void LoadAccounts()
        {
            var list = new List<dynamic>();
            try
            {
                var dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id, Code, Name FROM Accounts ORDER BY Code;";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) list.Add(new { Id = rdr.GetInt64(0), Code = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1), Name = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2), Display = (rdr.IsDBNull(1) ? "" : rdr.GetString(1)) + " - " + (rdr.IsDBNull(2) ? "" : rdr.GetString(2)) });
            }
            catch { }
            AccountCombo.ItemsSource = list;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false; Close();
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PatternBox.Text)) { MessageBox.Show("Enter a pattern.", "Rule", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (AccountCombo.SelectedItem == null) { MessageBox.Show("Select an account.", "Rule", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            Pattern = PatternBox.Text.Trim();
            var sel = AccountCombo.SelectedItem as dynamic;
            AccountId = sel != null ? Convert.ToInt64(sel.Id) : 0L;
            DialogResult = true; Close();
        }
    }
}
