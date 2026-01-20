using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class JournalPreviewWindow : Window
    {
        public JournalPreviewWindow()
        {
            InitializeComponent();
            FeedRowId = 0;
            CategoryAccountId = 0;
            BankLedgerAccountId = 0;
            Lines = new System.Collections.Generic.List<(long accountId, string desc, double debit, double credit)>();
        }

        public long FeedRowId { get; }
        public long CategoryAccountId { get; }
        public long BankLedgerAccountId { get; }
        public List<(long accountId, string desc, double debit, double credit)> Lines { get; }

        public JournalPreviewWindow(long feedRowId, long categoryAccountId, long bankLedgerAccountId, List<(long accountId, string desc, double debit, double credit)> lines)
        {
            InitializeComponent();
            FeedRowId = feedRowId; CategoryAccountId = categoryAccountId; BankLedgerAccountId = bankLedgerAccountId; Lines = lines;
            var display = new List<dynamic>();
            try
            {
                var dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                foreach (var l in lines)
                {
                    var name = "";
                    try
                    {
                        var q = conn.CreateCommand(); q.CommandText = "SELECT Code, Name FROM Accounts WHERE Id = $id LIMIT 1;"; q.Parameters.AddWithValue("$id", l.accountId);
                        using var r = q.ExecuteReader(); if (r.Read()) name = (r.IsDBNull(0) ? "" : r.GetString(0)) + " - " + (r.IsDBNull(1) ? "" : r.GetString(1));
                    }
                    catch { }
                    display.Add(new { AccountDisplay = name, Description = l.desc, Debit = l.debit, Credit = l.credit });
                }
            }
            catch { }
            LinesGrid.ItemsSource = display;
        }

        private void OnCancel(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }

        private void OnPost(object sender, RoutedEventArgs e)
        {
            // Caller will persist; just set dialog true to confirm
            DialogResult = true; Close();
        }
    }
}
