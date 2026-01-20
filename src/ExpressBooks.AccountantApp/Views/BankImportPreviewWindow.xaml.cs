using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class BankImportPreviewWindow : Window
    {
        public BankImportPreviewWindow()
        {
            InitializeComponent();
            CsvPath = string.Empty;
        }

        public string CsvPath { get; private set; }

        public BankImportPreviewWindow(string csvPath)
        {
            InitializeComponent();
            CsvPath = csvPath;
            LoadFromCsv(csvPath);
        }

        private void LoadFromCsv(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    MessageBox.Show("Failed to load CSV: path is empty.", "Preview", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                if (!File.Exists(path))
                {
                    MessageBox.Show($"Failed to load CSV: file not found ({path}).", "Preview", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var lines = File.ReadAllLines(path);
                if (lines.Length <= 1) return;
                var rows = lines.Skip(1).Select(l => ParseLine(l)).Where(r => r != null).Select(r => {
                    var rec = r!;
                    try
                    {
                        var dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
                        var cs = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
                        using var conn = new Microsoft.Data.Sqlite.SqliteConnection(cs);
                        conn.Open();
                        var aid = BankImportHelpers.FindRuleAccountId(conn, rec.Description + " " + rec.Party);
                        string acctDisplay = "";
                        if (aid.HasValue)
                        {
                            var q = conn.CreateCommand(); q.CommandText = "SELECT Code, Name FROM Accounts WHERE Id = $id LIMIT 1;"; q.Parameters.AddWithValue("$id", aid.Value);
                            using var r2 = q.ExecuteReader(); if (r2.Read()) acctDisplay = (r2.IsDBNull(0)?"":r2.GetString(0)) + " - " + (r2.IsDBNull(1)?"":r2.GetString(1));
                        }
                        conn.Close();
                        return new { Date = rec.Date, Account = acctDisplay, Description = rec.Description, Party = rec.Party, Out = rec.Out, In = rec.In, BankAccount = rec.BankAccount };
                    }
                    catch { return new { Date = rec.Date, Account = "", Description = rec.Description, Party = rec.Party, Out = rec.Out, In = rec.In, BankAccount = rec.BankAccount }; }
                }).ToList();
                PreviewGrid.ItemsSource = rows;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load CSV: {ex.Message}", "Preview", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private dynamic? ParseLine(string line)
        {
            // CSV expected: Date,Type,Check,Description,Party,Out,In,BankAccount
            var parts = ParseCsvLine(line);
            if (parts.Count < 8) return null;
            var dateStr = parts[0];
            var desc = parts[3];
            var party = parts[4];
            var outv = ParseMoney(parts[5]);
            var inv = ParseMoney(parts[6]);
            var bank = parts[7];
            var date = ParseUsDateString(dateStr);
            return new { Date = date, Description = desc, Party = party, Out = outv, In = inv, BankAccount = bank };
        }

        private static double ParseMoney(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return 0.0;
            s = s.Replace("$", "").Replace("\"", "").Trim();
            var neg = s.Contains("(") && s.Contains(")");
            s = s.Replace("(", "").Replace(")", "").Replace(",", "");
            if (double.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v)) return neg ? -v : v;
            return 0.0;
        }

        private static string ParseUsDateString(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return s;
            var formats = new[] { "M/d/yyyy", "MM/dd/yyyy", "M/d/yy", "MM/dd/yy", "yyyy-MM-dd" };
            if (DateTime.TryParseExact(s, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt)) return dt.ToString("MM/dd/yyyy");
            if (DateTime.TryParse(s, out dt)) return dt.ToString("MM/dd/yyyy");
            return s;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var res = new List<string>();
            bool inQuotes = false; var cur = string.Empty;
            for (int i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { res.Add(cur); cur = string.Empty; continue; }
                cur += c;
            }
            res.Add(cur);
            return res.Select(p => p.Trim()).ToList();
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void OnImport(object sender, RoutedEventArgs e)
        {
            // keep CsvPath as-is; caller will hand off
            DialogResult = true;
            Close();
        }

        private void OnImportAll(object sender, RoutedEventArgs e)
        {
            // mark DialogResult true and set a special tag on the window to indicate batch import
            this.Tag = "batch";
            DialogResult = true;
            Close();
        }
    }
}
