using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class ImportLogWindow : Window
    {
        public ImportLogWindow()
        {
            InitializeComponent();
            LoadLog();
        }

        private void LoadLog()
        {
            var rows = new List<dynamic>();
            try
            {
                var dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS ImportBatches (Id INTEGER PRIMARY KEY AUTOINCREMENT, FileName TEXT, CreatedAt TEXT, RowCount INTEGER DEFAULT 0);";
                cmd.ExecuteNonQuery();
                var q = conn.CreateCommand(); q.CommandText = "SELECT Id, FileName, CreatedAt, RowCount FROM ImportBatches ORDER BY CreatedAt DESC LIMIT 200;";
                using var rdr = q.ExecuteReader();
                while (rdr.Read()) rows.Add(new { Id = rdr.GetInt64(0), FileName = rdr.IsDBNull(1) ? "" : rdr.GetString(1), CreatedAt = rdr.IsDBNull(2) ? "" : rdr.GetString(2), RowCount = rdr.IsDBNull(3) ? 0 : rdr.GetInt64(3) });
            }
            catch { }
            LogGrid.ItemsSource = rows;
        }

        private void OnRefresh(object sender, RoutedEventArgs e) => LoadLog();

        private void OnUndo(object sender, RoutedEventArgs e)
        {
            var sel = LogGrid.SelectedItem as dynamic;
            if (sel == null) { MessageBox.Show("Select a batch to undo.", "Undo", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var id = Convert.ToInt64(sel.Id);
            var ok = MessageBox.Show($"Undo batch {id}? This will delete imported feed rows and any posted journals created from them.", "Undo Batch", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (ok != MessageBoxResult.Yes) return;
            try
            {
                var dbPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                var cs = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var tx = conn.BeginTransaction();
                // find posted journal ids for rows in this batch
                var q = conn.CreateCommand(); q.CommandText = "SELECT PostedJournalEntryId FROM BankFeed WHERE BatchId = $b AND Posted = 1 AND PostedJournalEntryId IS NOT NULL;"; q.Parameters.AddWithValue("$b", id);
                var toDelete = new List<long>();
                using var r = q.ExecuteReader(); while (r.Read()) { if (!r.IsDBNull(0)) toDelete.Add(r.GetInt64(0)); }
                foreach (var jid in toDelete)
                {
                    var delLines = conn.CreateCommand(); delLines.CommandText = "DELETE FROM JournalLines WHERE JournalEntryId = $jid;"; delLines.Parameters.AddWithValue("$jid", jid); delLines.ExecuteNonQuery();
                    var delEntry = conn.CreateCommand(); delEntry.CommandText = "DELETE FROM JournalEntries WHERE Id = $jid;"; delEntry.Parameters.AddWithValue("$jid", jid); delEntry.ExecuteNonQuery();
                }
                // delete bankfeed rows in batch
                var del = conn.CreateCommand(); del.CommandText = "DELETE FROM BankFeed WHERE BatchId = $b;"; del.Parameters.AddWithValue("$b", id); del.ExecuteNonQuery();
                // optionally remove batch record
                var delb = conn.CreateCommand(); delb.CommandText = "DELETE FROM ImportBatches WHERE Id = $b;"; delb.Parameters.AddWithValue("$b", id); delb.ExecuteNonQuery();
                tx.Commit();
                MessageBox.Show("Batch undone.", "Undo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadLog();
            }
            catch (Exception ex) { MessageBox.Show($"Undo failed: {ex.Message}", "Undo", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();
    }
}
