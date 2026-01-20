
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using ExpressBooks.Shared.UI;
using ExpressBooks.AccountantApp.ViewModels;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace ExpressBooks.AccountantApp
{
    /// <summary>
    /// Main window for AccountantApp. Handles dashboard and company selection.
    /// </summary>

    public partial class MainWindow : Window, System.ComponentModel.INotifyPropertyChanged
    {
        /// <summary>
        /// ViewModel for company management and selection.
        /// </summary>
        public ViewModels.CompaniesViewModel CompaniesVM { get; set; } = new();

        /// <summary>
        /// ViewModel for client management.
        /// </summary>
        public ViewModels.ClientsViewModel ClientsVM { get; set; } = new();


        // ViewModels for new modules
        public ViewModels.TransactionsViewModel TransactionsVM { get; set; } = new();
        public ViewModels.PayrollViewModel PayrollVM { get; set; } = new();

        // Navigation property for ContentControl
        private UserControl? _currentView;
        public UserControl? CurrentView
        {
            get => _currentView;
            set { _currentView = value; OnPropertyChanged(nameof(CurrentView)); }
        }

        // Navigation handlers

        public void ShowDashboard() => SafeNavigate(() => new Views.DashboardView(), "Dashboard");
        public void ShowCompanies() => SafeNavigate(() => new Views.CompaniesView(), "Companies");
        public void ShowClients() => SafeNavigate(() => new Views.ClientsView(), "Clients");
        public void ShowAccounting() => SafeNavigate(() => new Views.AccountingView(), "Accounting");
        public void ShowTransactions() {
            var v = new Views.TransactionsView();
            v.DataContext = TransactionsVM;
            SafeNavigate(() => v, "Transactions");
        }
        public void ShowPayroll() {
            var v = new Views.PayrollView();
            v.DataContext = PayrollVM;
            SafeNavigate(() => v, "Payroll");
        }
        public void ShowFileExchange() => SafeNavigate(() => new Views.FileExchangeView(), "FileExchange");
        public void ShowAuditLog() => SafeNavigate(() => new Views.AuditLogView(), "AuditLog");
        public void ShowInvitations() => SafeNavigate(() => new Views.InvitationsView(), "Invitations");
        public void ShowSettings() => SafeNavigate(() => new Views.SettingsView(), "Settings");

        private void SafeNavigate(System.Func<UserControl> factory, string name)
        {
            try
            {
                Console.WriteLine($"[NAV] Navigating to {name}...");
                var view = factory();
                CurrentView = view;
                Console.WriteLine($"[NAV] {name} loaded successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NAV][ERROR] Failed to load {name}: {ex}");
                // keep previous view; show a lightweight error view
                CurrentView = new Views.ErrorView(ex.Message + "\n" + ex.StackTrace);
            }
        }

        // INotifyPropertyChanged for navigation
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            ShowDashboard();
        }

        #region Navigation Button Handlers
            private void OnDashboardNav(object sender, RoutedEventArgs e) => ShowDashboard();
            private void OnCompaniesNav(object sender, RoutedEventArgs e) => ShowCompanies();
            private void OnClientsNav(object sender, RoutedEventArgs e) => ShowClients();
            private void OnAccountingNav(object sender, RoutedEventArgs e) => ShowAccounting();
            private void OnTransactionsNav(object sender, RoutedEventArgs e) => ShowTransactions();
            private void OnPayrollNav(object sender, RoutedEventArgs e) => ShowPayroll();
            private void OnFileExchangeNav(object sender, RoutedEventArgs e) => ShowFileExchange();
            private void OnAuditLogNav(object sender, RoutedEventArgs e) => ShowAuditLog();
            private void OnInvitationsNav(object sender, RoutedEventArgs e) => ShowInvitations();
            private void OnSettingsNav(object sender, RoutedEventArgs e) => ShowSettings();
        #endregion

        private void OnOpenCompany(object sender, RoutedEventArgs e)
        {
            if (CompaniesVM.SelectedCompany == null)
            {
                MessageBox.Show("Select a company first.", "Open Company", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenCompanyWorkspace(CompaniesVM.SelectedCompany.Id);
        }

        // cache per-company workspace instances so switching preserves state
        private readonly System.Collections.Generic.Dictionary<string, Views.CompanyWorkspaceView> _workspaces = new();

        private void OnToggleSidebar(object sender, RoutedEventArgs e)
        {
            if (Sidebar == null) return;
            Sidebar.Visibility = Sidebar.Visibility == Visibility.Collapsed ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OpenCompanyWorkspace(string companyId)
        {
            if (string.IsNullOrEmpty(companyId)) return;
            if (_workspaces.TryGetValue(companyId, out var cached))
            {
                CurrentView = cached;
                // restore selected tab
                var comp = CompaniesVM.Companies.FirstOrDefault(c => c.Id == companyId);
                if (comp != null && cached is Views.CompanyWorkspaceView cw && cw.WorkspaceTabs != null)
                {
                    cw.WorkspaceTabs.SelectedIndex = comp.WorkspaceTabIndex;
                }
                return;
            }
            var company = CompaniesVM.Companies.FirstOrDefault(c => c.Id == companyId);
            // Ensure company DB path is available and set global context
            string dbPath = company?.FilePath ?? string.Empty;
            if (string.IsNullOrWhiteSpace(dbPath))
            {
                dbPath = CompanyContext.ResolveDefaultDbPath(companyId);
                // create an empty DB file if missing
                try { if (!System.IO.File.Exists(dbPath)) System.IO.File.WriteAllBytes(dbPath, Array.Empty<byte>()); } catch { }
                // persist back to companies list / DB
                CompaniesVM.SetCompanyFilePath(companyId, dbPath);
            }
            CompanyContext.CurrentDbPath = dbPath;

            var view = new Views.CompanyWorkspaceView(companyId, company?.Name ?? "Company");
            _workspaces[companyId] = view;
            // restore selected tab
            if (company != null && view.WorkspaceTabs != null) view.WorkspaceTabs.SelectedIndex = company.WorkspaceTabIndex;
            // when tab changes, persist state
            if (view.WorkspaceTabs != null)
            {
                view.WorkspaceTabs.SelectionChanged += (s, ev) => { CompaniesVM.SetWorkspaceTab(companyId, view.WorkspaceTabs.SelectedIndex); };
            }
            CurrentView = view;
        }

        /// <summary>
        /// Debug helper: print company/account counts and save screenshots of key views.
        /// </summary>
        public void RunDebugChecks()
        {
            Console.WriteLine($"[DEBUG] Companies count: {CompaniesVM.Companies.Count}");
            // Ensure screenshots dir exists
            var outDir = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "tools", "screenshots");
            System.IO.Directory.CreateDirectory(outDir);

            // Show companies and render
            ShowCompanies();
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            if (CurrentView != null) SaveControlScreenshot(CurrentView, System.IO.Path.Combine(outDir, "companies.png"));
            Console.WriteLine($"[DEBUG] Saved companies screenshot to {outDir}");

            // Show accounting and render
            ShowAccounting();
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            if (CurrentView != null) SaveControlScreenshot(CurrentView, System.IO.Path.Combine(outDir, "accounting.png"));
            Console.WriteLine($"[DEBUG] Saved accounting screenshot to {outDir}");
        }

        private void SaveControlScreenshot(UserControl control, string path)
        {
            try
            {
                var size = new System.Windows.Size(control.ActualWidth > 0 ? control.ActualWidth : 800, control.ActualHeight > 0 ? control.ActualHeight : 600);
                control.Measure(new System.Windows.Size(size.Width, size.Height));
                control.Arrange(new System.Windows.Rect(new System.Windows.Point(0, 0), size));
                var rtb = new RenderTargetBitmap((int)size.Width, (int)size.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                rtb.Render(control);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(rtb));
                using var fs = System.IO.File.OpenWrite(path);
                encoder.Save(fs);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DEBUG] Screenshot failed: {ex}");
            }
        }

        #region Company Setup Event Handlers
        private void OnAddCompany(object sender, RoutedEventArgs e)
        {
            // Use new onboarding dialog for all company creation
            var onboarding = new ExpressBooks.Shared.UI.OnboardingDialog();
            if (onboarding.ShowDialog() == true)
            {
                // Resolve file path: onboarding.FileLocation may be a folder; create a DB file named after the company
                string fileLoc = onboarding.FileLocation ?? string.Empty;
                string companyDbPath = string.Empty;
                try
                {
                    if (string.IsNullOrWhiteSpace(fileLoc))
                    {
                        companyDbPath = CompanyContext.ResolveDefaultDbPath(onboarding.CompanyName.Replace(" ", "_"));
                    }
                    else
                    {
                        if (System.IO.Directory.Exists(fileLoc))
                        {
                            var safeName = onboarding.CompanyName.Replace(" ", "_");
                            companyDbPath = System.IO.Path.Combine(fileLoc, safeName + ".db");
                        }
                        else
                        {
                            // If it's a file path, use it directly
                            companyDbPath = fileLoc;
                        }
                    }
                    // ensure directory exists
                    var dir = System.IO.Path.GetDirectoryName(companyDbPath) ?? System.IO.Path.GetDirectoryName(CompanyContext.ResolveDefaultDbPath(onboarding.CompanyName.Replace(" ", "_")));
                    if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                    // create empty file if missing
                    if (!string.IsNullOrEmpty(companyDbPath) && !System.IO.File.Exists(companyDbPath)) System.IO.File.WriteAllBytes(companyDbPath, Array.Empty<byte>());
                }
                catch { companyDbPath = onboarding.FileLocation ?? string.Empty; }

                CompaniesVM.AddCompany(
                    onboarding.CompanyName,
                    onboarding.OwnerName,
                    onboarding.BusinessType,
                    companyDbPath
                );
            }
        }

        private void OnRemoveCompany(object sender, RoutedEventArgs e)
        {
            CompaniesVM.RemoveSelectedCompany();
        }
        #endregion

        #region Dashboard Event Handlers
        private void OnAddClient(object sender, RoutedEventArgs e) { }
        private void OnRemoveClient(object sender, RoutedEventArgs e) { }
        private void OnDashboardHeartbeat(object sender, RoutedEventArgs e) { }
        private void OnCopyLicenseInfo(object sender, RoutedEventArgs e) { }
        private void OnOpenLicenseSettings(object sender, RoutedEventArgs e) { }
        #endregion

        #region Module Navigation
        private void OnOpenAccounting(object sender, RoutedEventArgs e)
        {
            _ = MessageBox.Show("Accounting module coming soon.", "Accounting", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnOpenBank(object sender, RoutedEventArgs e)
        {
            _ = MessageBox.Show("Bank module coming soon.", "Bank", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnOpenPayroll(object sender, RoutedEventArgs e)
        {
            _ = MessageBox.Show("Payroll module coming soon.", "Payroll", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        #endregion
    }
}
