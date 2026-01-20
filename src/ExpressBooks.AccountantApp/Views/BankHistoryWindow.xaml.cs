using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class BankHistoryWindow : Window
    {
        public BankHistoryWindow()
        {
            InitializeComponent();
        }

        public BankHistoryWindow(string partyOrDesc)
        {
            InitializeComponent();
            LoadHistory(partyOrDesc);
        }

        private void LoadHistory(string key)
        {
            var rows = new List<dynamic>();
            try
            {
                var dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                // last 12 months
                var since = DateTime.UtcNow.AddMonths(-12).ToString("MM/dd/yyyy");
                cmd.CommandText = "SELECT Date, Description, Party, CategoryAccountId FROM BankFeed WHERE (Party LIKE $k OR Description LIKE $k) AND Date >= $since ORDER BY Date DESC LIMIT 200;";
                cmd.Parameters.AddWithValue("$k", "%" + key + "%");
                cmd.Parameters.AddWithValue("$since", since);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    var catId = rdr.IsDBNull(3) ? (long?)null : rdr.GetInt64(3);
                    var cat = "";
                    if (catId != null)
                    {
                        var q = conn.CreateCommand(); q.CommandText = "SELECT Code, Name FROM Accounts WHERE Id = $id LIMIT 1;"; q.Parameters.AddWithValue("$id", Convert.ToInt64(catId));
                        using var r2 = q.ExecuteReader(); if (r2.Read()) cat = (r2.IsDBNull(0) ? "" : r2.GetString(0)) + " - " + (r2.IsDBNull(1) ? "" : r2.GetString(1));
                    }
                    rows.Add(new { Date = rdr.GetString(0), Description = rdr.IsDBNull(1) ? "" : rdr.GetString(1), Party = rdr.IsDBNull(2) ? "" : rdr.GetString(2), Category = cat });
                }
            }
            catch { }
            HistoryGrid.ItemsSource = rows;
        }
    }
}
