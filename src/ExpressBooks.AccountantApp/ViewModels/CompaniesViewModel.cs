using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;
using Microsoft.Data.Sqlite;
using ExpressBooks.Shared.UI;

namespace ExpressBooks.AccountantApp.ViewModels
{
    /// <summary>
    /// ViewModel for managing companies and selection.
    /// </summary>
    public class CompaniesViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<CompanyInfo> Companies { get; } = new();
        private string? _dbPath;

        public CompaniesViewModel()
        {
            // Try to locate a local expressbooks-dev.db in the repo root or current directory
            var candidates = new[]
            {
                Path.Combine(Directory.GetCurrentDirectory(), "expressbooks-dev.db"),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "expressbooks-dev.db"),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "expressbooks-dev.db")
            };

            foreach (var c in candidates)
            {
                var full = Path.GetFullPath(c);
                if (File.Exists(full)) { _dbPath = full; break; }
            }

            if (!string.IsNullOrEmpty(_dbPath))
            {
                try
                {
                    var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                    using var conn = new SqliteConnection(cs);
                    conn.Open();
                    var cmd = conn.CreateCommand();
                        cmd.CommandText = "SELECT Id, Name, Owner, BusinessType, FilePath, WorkspaceState FROM Companies ORDER BY Id;";
                    using var rdr = cmd.ExecuteReader();
                    while (rdr.Read())
                    {
                            var idObj = rdr.IsDBNull(0) ? null : rdr.GetValue(0);
                            // use raw DB id as string (no DB- prefix)
                            var idStr = idObj != null ? idObj.ToString() ?? string.Empty : System.Guid.NewGuid().ToString();
                            var name = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1);
                            var owner = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2);
                                var btype = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3);
                                var fpath = rdr.IsDBNull(4) ? string.Empty : rdr.GetString(4);
                                var wsIndex = rdr.IsDBNull(5) ? 0 : rdr.GetInt32(5);
                                Companies.Add(new CompanyInfo { Id = idStr, Name = name, OwnerName = owner, BusinessType = btype, FilePath = fpath, WorkspaceTabIndex = wsIndex });
                    }
                }
                catch
                {
                    // ignore DB errors and fall back to sample data
                }
            }
            if (Companies.Count == 0)
            {
                // If we have a DB path, create a Companies table and seed a couple of defaults, then reload
                if (!string.IsNullOrEmpty(_dbPath))
                {
                    try
                    {
                        var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                        using var conn = new SqliteConnection(cs);
                        conn.Open();
                        var cmd = conn.CreateCommand();
                        cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Companies (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT,
                            Owner TEXT,
                            BusinessType TEXT,
                            FilePath TEXT,
                            CreatedAt TEXT
                        );";
                        cmd.ExecuteNonQuery();

                        var ins = conn.CreateCommand();
                        ins.CommandText = "INSERT INTO Companies (Name, Owner, BusinessType, CreatedAt) VALUES ($n,$o,$b,$c);";
                        ins.Parameters.AddWithValue("$n", "Sample Co"); ins.Parameters.AddWithValue("$o", "Owner One"); ins.Parameters.AddWithValue("$b", "Sole Proprietor"); ins.Parameters.AddWithValue("$c", System.DateTime.UtcNow.ToString("o"));
                        ins.ExecuteNonQuery();

                        ins = conn.CreateCommand();
                        ins.CommandText = "INSERT INTO Companies (Name, Owner, BusinessType, CreatedAt) VALUES ($n,$o,$b,$c);";
                        ins.Parameters.AddWithValue("$n", "NewCo"); ins.Parameters.AddWithValue("$o", "Owner Two"); ins.Parameters.AddWithValue("$b", "LLC"); ins.Parameters.AddWithValue("$c", System.DateTime.UtcNow.ToString("o"));
                        ins.ExecuteNonQuery();

                        // reload into collection
                        Companies.Clear();
                        var sel = conn.CreateCommand(); sel.CommandText = "SELECT Id, Name, Owner, BusinessType, FilePath, WorkspaceState FROM Companies ORDER BY Id;";
                        using var rdr = sel.ExecuteReader();
                        while (rdr.Read())
                        {
                            var idObj = rdr.IsDBNull(0) ? null : rdr.GetValue(0);
                            var idStr = idObj != null ? idObj.ToString() ?? string.Empty : System.Guid.NewGuid().ToString();
                            var name = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1);
                            var owner = rdr.IsDBNull(2) ? string.Empty : rdr.GetString(2);
                            var btype = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3);
                            var fpath = rdr.IsDBNull(4) ? string.Empty : rdr.GetString(4);
                            var ws = rdr.IsDBNull(5) ? 0 : rdr.GetInt32(5);
                            Companies.Add(new CompanyInfo { Id = idStr, Name = name, OwnerName = owner, BusinessType = btype, FilePath = fpath, WorkspaceTabIndex = ws });
                        }
                    }
                    catch { }
                }
                else
                {
                    // fallback sample data if no DB available
                    Companies.Add(new CompanyInfo { Id = "COMP-1001", Name = "Sample Co" });
                    Companies.Add(new CompanyInfo { Id = "COMP-2025", Name = "NewCo" });
                    Companies.Add(new CompanyInfo { Id = "COMP-3000", Name = "LegacyCo" });
                }
            }
        }

        private CompanyInfo? _selectedCompany;
        public CompanyInfo? SelectedCompany
        {
            get => _selectedCompany;
            set
            {
                _selectedCompany = value;
                OnPropertyChanged();
                // also notify dependent properties
                OnPropertyChanged(nameof(SelectedCompanyName));
            }
        }

        public string? SelectedCompanyId
        {
            get => SelectedCompany?.Id;
            set
            {
                var company = Companies.FirstOrDefault(c => c.Id == value);
                if (company != null)
                {
                    company.LastOpened = DateTime.UtcNow;
                    company.IsRecent = true;
                }
                SelectedCompany = company;
                OnPropertyChanged(nameof(SelectedCompanyId));
                OnPropertyChanged(nameof(SelectedCompanyName));
            }
        }

        public string? SelectedCompanyName => SelectedCompany?.Name;

        public void AddCompany(string name, string owner = "", string businessType = "", string filePath = "")
        {
            var now = DateTime.UtcNow;
            // persist to DB when available
            if (!string.IsNullOrEmpty(_dbPath))
            {
                try
                {
                    var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                    using var conn = new SqliteConnection(cs);
                    conn.Open();
                    var cmd = conn.CreateCommand();
                    cmd.CommandText = "CREATE TABLE IF NOT EXISTS Companies (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT, Owner TEXT, BusinessType TEXT, FilePath TEXT, CreatedAt TEXT, LastOpened TEXT, IsRecent INTEGER DEFAULT 0);";
                    cmd.ExecuteNonQuery();
                    var ins = conn.CreateCommand();
                    ins.CommandText = "INSERT INTO Companies (Name, Owner, BusinessType, FilePath, CreatedAt, LastOpened, IsRecent) VALUES ($n,$o,$b,$f,$c,$lo,$r);";
                    ins.Parameters.AddWithValue("$n", name);
                    ins.Parameters.AddWithValue("$o", owner);
                    ins.Parameters.AddWithValue("$b", businessType);
                    ins.Parameters.AddWithValue("$f", filePath);
                    ins.Parameters.AddWithValue("$c", now.ToString("o"));
                    ins.Parameters.AddWithValue("$lo", now.ToString("o"));
                    ins.Parameters.AddWithValue("$r", 1);
                    ins.ExecuteNonQuery();
                    var lid = conn.CreateCommand(); lid.CommandText = "SELECT last_insert_rowid();"; var lidObj = lid.ExecuteScalar(); var id = lidObj != null ? Convert.ToInt64(lidObj).ToString() : System.Guid.NewGuid().ToString();
                    var ci = new CompanyInfo { Id = id, Name = name, OwnerName = owner, BusinessType = businessType, FilePath = filePath, LastOpened = now, IsRecent = true };
                    Companies.Add(ci);
                    SelectedCompany = ci;
                    return;
                }
                catch { }
            }

            // fallback in-memory id when DB not available
            var newId = $"COMP-{Companies.Count + 1001}";
            var newCompany = new CompanyInfo { Id = newId, Name = name, OwnerName = owner, BusinessType = businessType, FilePath = filePath, LastOpened = now, IsRecent = true };
            Companies.Add(newCompany);
            SelectedCompany = newCompany;
        }
        public IEnumerable<CompanyInfo> GetRecentCompanies(int max = 5)
        {
            return Companies.OrderByDescending(c => c.LastOpened).Take(max);
        }

        public void SetWorkspaceTab(string companyId, int index)
        {
            if (string.IsNullOrEmpty(_dbPath)) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                try
                {
                    var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE Companies ADD COLUMN WorkspaceState INTEGER DEFAULT 0;";
                    alter.ExecuteNonQuery();
                }
                catch { }
                var cmd = conn.CreateCommand(); cmd.CommandText = "UPDATE Companies SET WorkspaceState = $s WHERE Id = $id;"; cmd.Parameters.AddWithValue("$s", index); cmd.Parameters.AddWithValue("$id", companyId); cmd.ExecuteNonQuery();
                var c = Companies.FirstOrDefault(x => x.Id == companyId);
                if (c != null) c.WorkspaceTabIndex = index;
            }
            catch { }
        }

        public void SetCompanyFilePath(string companyId, string path)
        {
            var c = Companies.FirstOrDefault(x => x.Id == companyId);
            if (c != null) c.FilePath = path;
            if (string.IsNullOrEmpty(_dbPath)) return;
            try
            {
                var cs = new SqliteConnectionStringBuilder { DataSource = _dbPath }.ToString();
                using var conn = new SqliteConnection(cs);
                conn.Open();
                try
                {
                    var alter = conn.CreateCommand();
                    alter.CommandText = "ALTER TABLE Companies ADD COLUMN FilePath TEXT DEFAULT '';";
                    alter.ExecuteNonQuery();
                }
                catch { }
                var cmd = conn.CreateCommand(); cmd.CommandText = "UPDATE Companies SET FilePath = $f WHERE Id = $id;"; cmd.Parameters.AddWithValue("$f", path); cmd.Parameters.AddWithValue("$id", companyId); cmd.ExecuteNonQuery();
            }
            catch { }
        }

        public void RemoveSelectedCompany()
        {
            if (SelectedCompany != null)
            {
                _ = Companies.Remove(SelectedCompany);
                SelectedCompany = Companies.FirstOrDefault();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
