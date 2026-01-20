using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class BankAccountsView : UserControl
    {
        private string _dbPath;
        public BankAccountsView()
        {
            InitializeComponent();
            _dbPath = ExpressBooks.AccountantApp.CompanyContext.CurrentDbPath ?? Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db"));
            EnsureTables();
            LoadBanks();
        }

        // Keep overload used by AccountingView when passing a CSV path or null
        public BankAccountsView(string? importCsv) : this()
        {
            if (!string.IsNullOrWhiteSpace(importCsv))
            {
                // Import as a batch by default when coming from preview
                ImportCsvWithBatch(importCsv);
            }
        }

        private void EnsureTables()
        {
            
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS BankAccounts (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        AccountNumber TEXT NULL
                    );
                    CREATE TABLE IF NOT EXISTS BankFeed (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        BankAccountId INTEGER NOT NULL,
                        Date TEXT NOT NULL,
                        Type TEXT NULL,
                        CheckNumber TEXT NULL,
                        Description TEXT NULL,
                        Party TEXT NULL,
                        Out REAL DEFAULT 0,
                        In REAL DEFAULT 0,
                        Deleted INTEGER DEFAULT 0,
                        CategoryAccountId INTEGER NULL,
                        Posted INTEGER DEFAULT 0,
                        PostedJournalEntryId INTEGER NULL,
                        FOREIGN KEY(BankAccountId) REFERENCES BankAccounts(Id) ON DELETE CASCADE
                    );";
                cmd.ExecuteNonQuery();
                // attempt to add column for older DBs (ignore errors if already exists)
                try
                {
                    var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE BankFeed ADD COLUMN CategoryAccountId INTEGER;";
                    alter.ExecuteNonQuery();
                }
                catch { }
                try
                {
                    var alter2 = conn.CreateCommand();
                    alter2.CommandText = "ALTER TABLE BankFeed ADD COLUMN Posted INTEGER DEFAULT 0;";
                    alter2.ExecuteNonQuery();
                }
                catch { }
                try
                {
                    var alter3 = conn.CreateCommand();
                    alter3.CommandText = "ALTER TABLE BankFeed ADD COLUMN PostedJournalEntryId INTEGER;";
                    alter3.ExecuteNonQuery();
                }
                catch { }
                // Ensure Journal tables exist
                try
                {
                    var j = conn.CreateCommand();
                    j.CommandText = @"CREATE TABLE IF NOT EXISTS JournalEntries (Id INTEGER PRIMARY KEY AUTOINCREMENT, Date TEXT NOT NULL, Description TEXT NULL, CreatedAt TEXT NULL);
                                     CREATE TABLE IF NOT EXISTS JournalLines (Id INTEGER PRIMARY KEY AUTOINCREMENT, JournalEntryId INTEGER NOT NULL, AccountId INTEGER NULL, Description TEXT NULL, Debit REAL DEFAULT 0, Credit REAL DEFAULT 0, FOREIGN KEY(JournalEntryId) REFERENCES JournalEntries(Id) );";
                    j.ExecuteNonQuery();
                }
                catch { }
            }
            catch { }
        }

        private void LoadBanks()
        {
            var list = new List<dynamic>();
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id, Name, AccountNumber FROM BankAccounts ORDER BY Id;";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) list.Add(new { Id = rdr.GetInt64(0), Name = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1), AccountNumber = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2) });
            }
            catch { }
            BanksList.ItemsSource = list;
            // refresh accounts combo when banks list changes
            LoadAccounts();
        }

        private void OnAddBank(object sender, System.Windows.RoutedEventArgs e)
        {
            var name = BankNameBox.Text.Trim();
            var num = BankNumberBox.Text.Trim();
            if (string.IsNullOrEmpty(name)) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "INSERT INTO BankAccounts (Name, AccountNumber) VALUES ($n,$a);";
                cmd.Parameters.AddWithValue("$n", name);
                cmd.Parameters.AddWithValue("$a", num);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { Console.WriteLine($"[BANK] Add failed: {ex}"); }
            BankNameBox.Text = string.Empty; BankNumberBox.Text = string.Empty;
            LoadBanks();
        }

        private void OnBankSelected(object sender, SelectionChangedEventArgs e)
        {
            var sel = BanksList.SelectedItem as dynamic;
            if (sel == null) { BankFeedGrid.ItemsSource = null; return; }
            var bankId = ToLong(sel.Id);
            LoadFeed(bankId);
        }

        private class FeedRow
        {
            public long Id { get; set; }
            public string Date { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string CheckNumber { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Party { get; set; } = string.Empty;
            public double Out { get; set; }
            public double In { get; set; }
            public long? CategoryAccountId { get; set; }
            public int Posted { get; set; }
            public long? PostedJournalEntryId { get; set; }
            public int Deleted { get; set; }
            private bool _selected;
            public bool Selected
            {
                get => _selected;
                set
                {
                    if (_selected == value) return;
                    _selected = value;
                    PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Selected)));
                }
            }

            public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        }

        private List<FeedRow> _currentFeedRows = new();

        private void LoadFeed(long bankId)
        {
            // default to Bank Feed tab
            LoadFeedFor(bankId, "feed");
        }

        private void LoadFeedFor(long bankId, string mode)
        {
            var rows = new List<FeedRow>();
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                if (mode == "posted")
                    cmd.CommandText = "SELECT Id, Date, Type, CheckNumber, Description, Party, Out, In, CategoryAccountId, Posted, Deleted FROM BankFeed WHERE BankAccountId = $b AND Posted = 1 ORDER BY Date DESC;";
                else if (mode == "deleted")
                    cmd.CommandText = "SELECT Id, Date, Type, CheckNumber, Description, Party, Out, In, CategoryAccountId, Posted, Deleted FROM BankFeed WHERE BankAccountId = $b AND Deleted = 1 ORDER BY Date DESC;";
                else
                    cmd.CommandText = "SELECT Id, Date, Type, CheckNumber, Description, Party, Out, In, CategoryAccountId, Posted, Deleted FROM BankFeed WHERE BankAccountId = $b AND Posted = 0 AND Deleted = 0 ORDER BY Date DESC;";
                cmd.Parameters.AddWithValue("$b", bankId);
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) rows.Add(new FeedRow { Id = rdr.GetInt64(0), Date = rdr.GetString(1), Type = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2), CheckNumber = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3), Description = rdr.IsDBNull(4) ? string.Empty : rdr.GetString(4), Party = rdr.IsDBNull(5) ? string.Empty : rdr.GetString(5), Out = rdr.IsDBNull(6) ? 0.0 : rdr.GetDouble(6), In = rdr.IsDBNull(7) ? 0.0 : rdr.GetDouble(7), CategoryAccountId = rdr.IsDBNull(8) ? (long?)null : rdr.GetInt64(8), Posted = rdr.IsDBNull(9) ? 0 : rdr.GetInt32(9), Deleted = rdr.IsDBNull(10) ? 0 : rdr.GetInt32(10) });
            }
            catch { }
            _currentFeedRows = rows;
            // hook property changed on rows to update selected summary when checkboxes toggle
            foreach (var r in _currentFeedRows)
            {
                r.PropertyChanged -= FeedRow_PropertyChanged;
                r.PropertyChanged += FeedRow_PropertyChanged;
            }
            // bind to proper grid depending on mode
            if (mode == "posted") PostedGrid.ItemsSource = rows;
            else if (mode == "deleted") DeletedGrid.ItemsSource = rows;
            else BankFeedGrid.ItemsSource = rows;
            UpdateSelectedSummary();
        }

        private void FeedRow_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FeedRow.Selected))
            {
                UpdateSelectedSummary();
            }
        }

        private void LoadAccounts()
        {
            var list = new List<dynamic>();
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Id, Code, Name FROM Accounts ORDER BY Code;";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read()) list.Add(new { Id = rdr.GetInt64(0), Code = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1), Name = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2), Display = (rdr.IsDBNull(1) ? "" : rdr.GetString(1)) + " - " + (rdr.IsDBNull(2) ? "" : rdr.GetString(2)) });
            }
            catch { }
            AccountsComboBox.ItemsSource = list;
            // keep selected summary fresh when accounts refreshed
            UpdateSelectedSummary();
        }

        private static long ToLong(object? o)
        {
            if (o == null) return 0L;
            try
            {
                if (o is long l) return l;
                if (o is int i) return i;
                return Convert.ToInt64(o);
            }
            catch { return 0L; }
        }

        private void OnFeedSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var sel = BankFeedGrid.SelectedItem as FeedRow;
            if (sel == null)
            {
                AccountsComboBox.SelectedItem = null;
                return;
            }
            LoadAccounts();
            if (sel.CategoryAccountId != null)
            {
                var match = (AccountsComboBox.ItemsSource as IEnumerable<dynamic>)?.FirstOrDefault(a => a.Id == ToLong(sel.CategoryAccountId));
                AccountsComboBox.SelectedItem = match;
            }
            else AccountsComboBox.SelectedItem = null;
        }

        private void OnApplyCategory(object sender, System.Windows.RoutedEventArgs e)
        {
            var sel = BankFeedGrid.SelectedItem as FeedRow;
            if (sel == null) { MessageBox.Show("Select a feed row first.", "Apply Category", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var acct = AccountsComboBox.SelectedItem as dynamic;
            if (acct == null) { MessageBox.Show("Select an account to apply.", "Apply Category", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE BankFeed SET CategoryAccountId = $a WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$a", ToLong(acct.Id));
                cmd.Parameters.AddWithValue("$id", ToLong(sel.Id));
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { MessageBox.Show($"Failed to save category: {ex.Message}", "Apply Category", MessageBoxButton.OK, MessageBoxImage.Error); }
            // refresh feed
            var bankSel = BanksList.SelectedItem as dynamic;
            if (bankSel != null) LoadFeed(ToLong(bankSel.Id));
        }

        private void OnPost(object sender, System.Windows.RoutedEventArgs e)
        {
            var sel = BankFeedGrid.SelectedItem as FeedRow;
            if (sel == null) { MessageBox.Show("Select a feed row to post.", "Post", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var isPosted = false;
            try { isPosted = sel.Posted != 0; } catch { isPosted = false; }
            if (isPosted) { MessageBox.Show("This transaction is already posted.", "Post", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var acct = AccountsComboBox.SelectedItem as dynamic;
            if (acct == null) { MessageBox.Show("Select a category account before posting.", "Post", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var bankSel = BanksList.SelectedItem as dynamic;
            try
            {
                // determine bank ledger account id
                var bankAccountId = bankSel != null ? ToLong(bankSel.Id) : 0L;
                using var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString());
                conn.Open();
                var bankLedgerId = FindOrCreateBankLedgerAccount(conn, bankAccountId);
                // generate preview lines
                var lines = BankImportHelpers.GenerateJournalLinesForFeed(sel, ToLong(acct.Id), bankLedgerId);
                var preview = new JournalPreviewWindow(ToLong(sel.Id), ToLong(acct.Id), bankLedgerId, lines);
                if (preview.ShowDialog() == true)
                {
                    using var tx = conn.BeginTransaction();
                    // create journal entry
                    var jCmd = conn.CreateCommand();
                    jCmd.CommandText = "INSERT INTO JournalEntries (Date, Description, CreatedAt) VALUES ($d,$desc,$c);";
                    jCmd.Parameters.AddWithValue("$d", sel.Date);
                    jCmd.Parameters.AddWithValue("$desc", sel.Description ?? sel.Party ?? "Bank import");
                    jCmd.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o"));
                    jCmd.ExecuteNonQuery();
                    var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); var journalId = lidObj != null ? Convert.ToInt64(lidObj) : 0L;

                    // persist lines
                    foreach (var l in lines)
                    {
                        var cmd = conn.CreateCommand(); cmd.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Description, Debit, Credit) VALUES ($jid,$aid,$desc,$dr,$cr);";
                        cmd.Parameters.AddWithValue("$jid", journalId); cmd.Parameters.AddWithValue("$aid", ToLong(l.accountId)); cmd.Parameters.AddWithValue("$desc", l.desc); cmd.Parameters.AddWithValue("$dr", l.debit); cmd.Parameters.AddWithValue("$cr", l.credit); cmd.ExecuteNonQuery();
                    }

                    // mark feed row posted
                    var up = conn.CreateCommand(); up.CommandText = "UPDATE BankFeed SET Posted = 1, PostedJournalEntryId = $jid WHERE Id = $id;"; up.Parameters.AddWithValue("$jid", journalId); up.Parameters.AddWithValue("$id", ToLong(sel.Id)); up.ExecuteNonQuery();
                    tx.Commit();
                    MessageBox.Show("Transaction posted to journal.", "Post", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Posting failed: {ex.Message}", "Post", MessageBoxButton.OK, MessageBoxImage.Error); }
            // refresh
            bankSel = BanksList.SelectedItem as dynamic;
            if (bankSel != null) LoadFeed(ToLong(bankSel.Id));
        }

        private long FindOrCreateBankLedgerAccount(SqliteConnection conn, long bankAccountId)
        {
            // try to find Accounts row matching bank name
            try
            {
                var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT Name FROM BankAccounts WHERE Id = $id LIMIT 1;"; cmd.Parameters.AddWithValue("$id", bankAccountId);
                var nameObj = cmd.ExecuteScalar();
                var bankName = nameObj == null ? "Bank" : Convert.ToString(nameObj);

                var f = conn.CreateCommand();
                f.CommandText = "SELECT Id FROM Accounts WHERE Name LIKE $n LIMIT 1;"; f.Parameters.AddWithValue("$n", "%" + bankName + "%");
                var idObj = f.ExecuteScalar();
                if (idObj != null) return Convert.ToInt64(idObj);

                // try find an account with Code starting with 10
                var c = conn.CreateCommand(); c.CommandText = "SELECT Id FROM Accounts WHERE Code LIKE '10%' LIMIT 1;";
                var id2 = c.ExecuteScalar(); if (id2 != null) return Convert.ToInt64(id2);

                // create a Bank Clearing account
                var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO Accounts (Code, Name) VALUES ($c,$n);"; ins.Parameters.AddWithValue("$c", "1010"); ins.Parameters.AddWithValue("$n", bankName + " (Bank)"); ins.ExecuteNonQuery();
                var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); return lidObj != null ? Convert.ToInt64(lidObj) : 0L;
            }
            catch { return 0; }
        }

        private void OnPostMenu(object sender, System.Windows.RoutedEventArgs e)
        {
            var menu = new System.Windows.Controls.ContextMenu();
            var miRule = new System.Windows.Controls.MenuItem { Header = "Create Rule from Selection" };
            miRule.Click += (s, ev) => OnCreateRule();
            var miDate = new System.Windows.Controls.MenuItem { Header = "Modify Date" };
            miDate.Click += (s, ev) => OnModifyDate();
            var miHist = new System.Windows.Controls.MenuItem { Header = "Categorization History" };
            miHist.Click += (s, ev) => OnShowHistory();
            menu.Items.Add(miRule); menu.Items.Add(miDate); menu.Items.Add(miHist);
            var miUndo = new System.Windows.Controls.MenuItem { Header = "Undo Post" };
            miUndo.Click += (s, ev) => OnUndoPost();
            menu.Items.Add(miUndo);
            menu.IsOpen = true;
        }

        private void OnPostedSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var sel = PostedGrid.SelectedItem as FeedRow;
            if (sel == null) { AccountsComboBox.SelectedItem = null; return; }
            LoadAccounts();
            if (sel.CategoryAccountId != null)
            {
                var match = (AccountsComboBox.ItemsSource as IEnumerable<dynamic>)?.FirstOrDefault(a => a.Id == ToLong(sel.CategoryAccountId));
                AccountsComboBox.SelectedItem = match;
            }
            else AccountsComboBox.SelectedItem = null;
        }

        private void OnDeletedSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var sel = DeletedGrid.SelectedItem as FeedRow;
            if (sel == null) { AccountsComboBox.SelectedItem = null; return; }
            LoadAccounts();
            if (sel.CategoryAccountId != null)
            {
                var match = (AccountsComboBox.ItemsSource as IEnumerable<dynamic>)?.FirstOrDefault(a => a.Id == ToLong(sel.CategoryAccountId));
                AccountsComboBox.SelectedItem = match;
            }
            else AccountsComboBox.SelectedItem = null;
        }

        private void OnCreateRule()
        {
            var sel = BankFeedGrid.SelectedItem as dynamic;
            if (sel == null) { MessageBox.Show("Select a feed row first.", "Create Rule", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var wnd = new BankRuleWindow(sel.Description ?? sel.Party ?? "");
            if (wnd.ShowDialog() == true)
            {
                try
                {
                    var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                    using var conn = new SqliteConnection(cs);
                    conn.Open();
                    var cmd = conn.CreateCommand(); cmd.CommandText = "CREATE TABLE IF NOT EXISTS BankRules (Id INTEGER PRIMARY KEY AUTOINCREMENT, Pattern TEXT, AccountId INTEGER, CreatedAt TEXT);"; cmd.ExecuteNonQuery();
                    var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO BankRules (Pattern, AccountId, CreatedAt) VALUES ($p,$a,$c);"; ins.Parameters.AddWithValue("$p", wnd.Pattern); ins.Parameters.AddWithValue("$a", ToLong(wnd.AccountId)); ins.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o")); ins.ExecuteNonQuery();
                    MessageBox.Show("Rule saved.", "Rule", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Failed to save rule: {ex.Message}", "Rule", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
        }

        private void OnModifyDate()
        {
            var sel = BankFeedGrid.SelectedItem as dynamic;
            if (sel == null) { MessageBox.Show("Select a feed row first.", "Modify Date", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var dlg = new ModifyDateWindow(sel.Date);
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                    using var conn = new SqliteConnection(cs);
                    conn.Open();
                    var cmd = conn.CreateCommand(); cmd.CommandText = "UPDATE BankFeed SET Date = $d WHERE Id = $id;"; cmd.Parameters.AddWithValue("$d", dlg.SelectedDate); cmd.Parameters.AddWithValue("$id", ToLong(sel.Id)); cmd.ExecuteNonQuery();
                    MessageBox.Show("Date updated.", "Modify Date", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex) { MessageBox.Show($"Failed to modify date: {ex.Message}", "Modify Date", MessageBoxButton.OK, MessageBoxImage.Error); }
                var bankSel = BanksList.SelectedItem as dynamic; if (bankSel != null) LoadFeed(ToLong(bankSel.Id));
            }
        }

        private void OnShowHistory()
        {
            var sel = BankFeedGrid.SelectedItem as dynamic;
            if (sel == null) { MessageBox.Show("Select a feed row first.", "History", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var wnd = new BankHistoryWindow(sel.Party ?? sel.Description ?? "");
            wnd.ShowDialog();
        }

        private void OnUndoPost()
        {
            var sel = BankFeedGrid.SelectedItem as FeedRow;
            if (sel == null) { MessageBox.Show("Select a feed row first.", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try { if (sel.Posted == 0) { MessageBox.Show("This transaction is not posted.", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Information); return; } } catch { MessageBox.Show("This transaction is not posted.", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                long jid = 0;
                try { jid = ToLong(sel.PostedJournalEntryId); } catch { jid = 0; }
                if (jid == 0) { MessageBox.Show("No journal entry linked.", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                using var tx = conn.BeginTransaction();
                var delLines = conn.CreateCommand(); delLines.CommandText = "DELETE FROM JournalLines WHERE JournalEntryId = $jid;"; delLines.Parameters.AddWithValue("$jid", jid); delLines.ExecuteNonQuery();
                var delEntry = conn.CreateCommand(); delEntry.CommandText = "DELETE FROM JournalEntries WHERE Id = $jid;"; delEntry.Parameters.AddWithValue("$jid", jid); delEntry.ExecuteNonQuery();
                var upd = conn.CreateCommand(); upd.CommandText = "UPDATE BankFeed SET Posted = 0, PostedJournalEntryId = NULL WHERE Id = $id;"; upd.Parameters.AddWithValue("$id", sel.Id); upd.ExecuteNonQuery();
                tx.Commit();
                MessageBox.Show("Undo completed.", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show($"Undo failed: {ex.Message}", "Undo Post", MessageBoxButton.OK, MessageBoxImage.Error); }
            var bankSel = BanksList.SelectedItem as dynamic; if (bankSel != null) LoadFeed(ToLong(bankSel.Id));
        }

        public void ImportCsv(string path, long? batchId = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    Console.WriteLine("[BANK] ImportCsv called with empty path");
                    return;
                }
                if (!File.Exists(path))
                {
                    Console.WriteLine($"[BANK] ImportCsv file not found: {path}");
                    return;
                }
                var lines = File.ReadAllLines(path);
                // Expect header: Date,Type,Check,Description,Party,Out,In,BankAccount
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
            using var tx = conn.BeginTransaction();
                foreach (var ln in lines.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(ln)) continue;
                    var parts = BankImportHelpers.ParseCsvLine(ln);
                    if (parts.Count < 8) continue;
                    var date = BankImportHelpers.ParseUsDateString(parts[0]); var type = parts[1]; var check = parts[2]; var desc = parts[3]; var party = parts[4]; var outv = BankImportHelpers.ParseMoney(parts[5]); var inv = BankImportHelpers.ParseMoney(parts[6]); var bankName = parts[7];
                    // find or insert bank account
                    var find = conn.CreateCommand(); find.CommandText = "SELECT Id FROM BankAccounts WHERE Name = $n LIMIT 1;"; find.Parameters.AddWithValue("$n", bankName);
                    var idObj = find.ExecuteScalar();
                    long bankId;
                    if (idObj == null)
                    {
                        var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO BankAccounts (Name) VALUES ($n);"; ins.Parameters.AddWithValue("$n", bankName); ins.ExecuteNonQuery();
                        var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); bankId = lidObj != null ? Convert.ToInt64(lidObj) : 0L;
                    }
                    else bankId = Convert.ToInt64(idObj);

                    // find matching rule
                    long? categoryId = null;
                    try { categoryId = BankImportHelpers.FindRuleAccountId(conn, desc + " " + party); } catch { }

                    var insLine = conn.CreateCommand();
                    insLine.CommandText = "INSERT INTO BankFeed (BankAccountId, Date, Type, CheckNumber, Description, Party, Out, In, CategoryAccountId) VALUES ($b,$d,$t,$c,$desc,$p,$o,$i,$cat);";
                    insLine.Parameters.AddWithValue("$b", bankId);
                    insLine.Parameters.AddWithValue("$d", date);
                    insLine.Parameters.AddWithValue("$t", type);
                    insLine.Parameters.AddWithValue("$c", check);
                    insLine.Parameters.AddWithValue("$desc", desc);
                    insLine.Parameters.AddWithValue("$p", party);
                    insLine.Parameters.AddWithValue("$o", outv);
                    insLine.Parameters.AddWithValue("$i", inv);
                    insLine.Parameters.AddWithValue("$cat", categoryId.HasValue ? (object)categoryId.Value : DBNull.Value);
                    if (batchId.HasValue) insLine.CommandText = insLine.CommandText.Replace("VALUES ($b,$d,$t,$c,$desc,$p,$o,$i,$cat);", "VALUES ($b,$d,$t,$c,$desc,$p,$o,$i,$cat,$batch);");
                    if (batchId.HasValue) insLine.Parameters.AddWithValue("$batch", batchId.Value);
                    insLine.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch (Exception ex) { Console.WriteLine($"[BANK] Import failed: {ex}"); }
            LoadBanks();
        }

        // Batch actions and summary
        private void UpdateSelectedSummary()
        {
            var selSumOut = _currentFeedRows.Where(r => r.Selected).Sum(r => r.Out);
            var selSumIn = _currentFeedRows.Where(r => r.Selected).Sum(r => r.In);
            SelectedSummary.Text = $"Selected: Out=${selSumOut:F2} In=${selSumIn:F2}";
        }

        private IEnumerable<FeedRow> GetSelectedRows()
        {
            return _currentFeedRows.Where(r => r.Selected).ToList();
        }

        private void OnPostSelected(object sender, RoutedEventArgs e)
        {
            var selRows = GetSelectedRows().ToList();
            if (!selRows.Any()) { MessageBox.Show("Select rows to post.", "Post Selected", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            var acct = AccountsComboBox.SelectedItem as dynamic;
            if (acct == null) { MessageBox.Show("Select a category account before posting.", "Post Selected", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                var bankSel = BanksList.SelectedItem as dynamic;
                var bankId = ToLong(bankSel?.Id);
                using var tx = conn.BeginTransaction();
                foreach (var r in selRows)
                {
                    if (r.Posted != 0) continue;
                    var bankLedgerId = FindOrCreateBankLedgerAccount(conn, bankId);
                    var lines = BankImportHelpers.GenerateJournalLinesForFeed(new { Id = r.Id, Date = r.Date, Description = r.Description, Party = r.Party, Out = r.Out, In = r.In }, ToLong(acct.Id), bankLedgerId);
                    var jCmd = conn.CreateCommand();
                    jCmd.CommandText = "INSERT INTO JournalEntries (Date, Description, CreatedAt) VALUES ($d,$desc,$c);";
                    jCmd.Parameters.AddWithValue("$d", r.Date);
                    jCmd.Parameters.AddWithValue("$desc", r.Description ?? r.Party ?? "Bank import");
                    jCmd.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o"));
                    jCmd.ExecuteNonQuery();
                    var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); var journalId = lidObj != null ? Convert.ToInt64(lidObj) : 0L;
                    foreach (var l in lines)
                    {
                        var cmd = conn.CreateCommand(); cmd.CommandText = "INSERT INTO JournalLines (JournalEntryId, AccountId, Description, Debit, Credit) VALUES ($jid,$aid,$desc,$dr,$cr);";
                        cmd.Parameters.AddWithValue("$jid", journalId); cmd.Parameters.AddWithValue("$aid", ToLong(l.accountId)); cmd.Parameters.AddWithValue("$desc", l.desc); cmd.Parameters.AddWithValue("$dr", l.debit); cmd.Parameters.AddWithValue("$cr", l.credit); cmd.ExecuteNonQuery();
                    }
                    var up = conn.CreateCommand(); up.CommandText = "UPDATE BankFeed SET Posted = 1, PostedJournalEntryId = $jid WHERE Id = $id;"; up.Parameters.AddWithValue("$jid", journalId); up.Parameters.AddWithValue("$id", r.Id); up.ExecuteNonQuery();
                }
                tx.Commit();
                MessageBox.Show("Selected transactions posted.", "Post Selected", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show($"Batch post failed: {ex.Message}", "Post Selected", MessageBoxButton.OK, MessageBoxImage.Error); }
            var bankSel2 = BanksList.SelectedItem as dynamic; if (bankSel2 != null) LoadFeedFor(ToLong(bankSel2.Id), "feed");
        }

        private void OnDeleteSelected(object sender, RoutedEventArgs e)
        {
            var selRows = GetSelectedRows().ToList();
            if (!selRows.Any()) { MessageBox.Show("Select rows to delete.", "Delete Selected", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (MessageBox.Show($"Mark {selRows.Count} selected rows as deleted?","Delete Selected", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var tx = conn.BeginTransaction();
                foreach (var r in selRows)
                {
                    var up = conn.CreateCommand(); up.CommandText = "UPDATE BankFeed SET Deleted = 1 WHERE Id = $id;"; up.Parameters.AddWithValue("$id", r.Id); up.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch (Exception ex) { MessageBox.Show($"Delete failed: {ex.Message}", "Delete Selected", MessageBoxButton.OK, MessageBoxImage.Error); }
            var bankSel = BanksList.SelectedItem as dynamic; if (bankSel != null) LoadFeedFor(ToLong(bankSel.Id), "feed");
        }

        private void OnUndeleteSelected(object sender, RoutedEventArgs e)
        {
            var selRows = GetSelectedRows().ToList();
            if (!selRows.Any()) { MessageBox.Show("Select rows to undelete.", "Undelete Selected", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                using var tx = conn.BeginTransaction();
                foreach (var r in selRows)
                {
                    var up = conn.CreateCommand(); up.CommandText = "UPDATE BankFeed SET Deleted = 0 WHERE Id = $id;"; up.Parameters.AddWithValue("$id", r.Id); up.ExecuteNonQuery();
                }
                tx.Commit();
            }
            catch (Exception ex) { MessageBox.Show($"Undelete failed: {ex.Message}", "Undelete Selected", MessageBoxButton.OK, MessageBoxImage.Error); }
            var bankSel = BanksList.SelectedItem as dynamic; if (bankSel != null) LoadFeedFor(ToLong(bankSel.Id), "deleted");
        }

        public void ImportCsvWithBatch(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                // create batch record
                var bcmd = conn.CreateCommand();
                bcmd.CommandText = "CREATE TABLE IF NOT EXISTS ImportBatches (Id INTEGER PRIMARY KEY AUTOINCREMENT, FileName TEXT, CreatedAt TEXT, RowCount INTEGER DEFAULT 0);";
                bcmd.ExecuteNonQuery();
                var ins = conn.CreateCommand(); ins.CommandText = "INSERT INTO ImportBatches (FileName, CreatedAt) VALUES ($f,$c);"; ins.Parameters.AddWithValue("$f", Path.GetFileName(path)); ins.Parameters.AddWithValue("$c", DateTime.UtcNow.ToString("o")); ins.ExecuteNonQuery();
                var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj2 = lid.ExecuteScalar(); var batchId = lidObj2 != null ? Convert.ToInt64(lidObj2) : 0L;
                conn.Close();
                // call internal import with batch id
                ImportCsv(path, batchId);
                // update rowcount
                try
                {
                    using var conn2 = new SqliteConnection(cs);
                    conn2.Open();
                    var cnt = conn2.CreateCommand(); cnt.CommandText = "SELECT COUNT(1) FROM BankFeed WHERE BatchId = $b;"; cnt.Parameters.AddWithValue("$b", batchId);
                    var rc = Convert.ToInt64(cnt.ExecuteScalar());
                    var up = conn2.CreateCommand(); up.CommandText = "UPDATE ImportBatches SET RowCount = $r WHERE Id = $id;"; up.Parameters.AddWithValue("$r", rc); up.Parameters.AddWithValue("$id", batchId); up.ExecuteNonQuery();
                }
                catch { }
                MessageBox.Show("Import complete.", "Import", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show($"Import failed: {ex.Message}", "Import", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}
