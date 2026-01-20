using System;
using System.Text;
using System.Windows;
using ExpressBooks.Licensing;
using ExpressBooks.Shared.UI;

namespace ExpressBooks.ClientApp;

public partial class MainWindow : Window
{
    private const string Edition = "ClientEdition";
    private static readonly string DefaultLicenseServiceUrl =
        Environment.GetEnvironmentVariable("EXPRESSBOOKS_LICENSE_URL") ?? "http://localhost:5107";

    private readonly LicensingClientFactory _licensingClientFactory;
    private readonly ActivationViewModel _viewModel;

    public MainWindow(LicensingClientFactory licensingClientFactory)
    {
        _licensingClientFactory = licensingClientFactory;
        _viewModel = new ActivationViewModel
        {
            DeviceId = Environment.MachineName,
            ServiceUrl = DefaultLicenseServiceUrl
        };
        InitializeComponent();
        DataContext = _viewModel;
        this.Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // Show activation dialog only if not licensed
        // Activation handled in main window UI (OnActivate)
        if (_viewModel.IsLicensed)
        {
            // License is active, go straight to dashboard
            var dash = new DashboardWindow(_viewModel) { Owner = this };
            dash.Show();
            Hide();
            dash.Closed += (_, _) => Show();
        }
    }

    private async void OnActivate(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsLicensed)
        {
            _viewModel.Status = "License already active. Use Heartbeat to refresh.";
            return;
        }

        // ...existing activation logic...

        // After successful activation, hide activation screen and show onboarding
        if (_viewModel.IsLicensed)
        {
            Hide();
            var onboarding = new OnboardingDialog();
            onboarding.Owner = this;
            if (onboarding.ShowDialog() == true)
            {
                // Onboarding complete, open dashboard
                var dash = new DashboardWindow(_viewModel) { Owner = this };
                dash.Show();
                dash.Closed += (_, _) => Show();
            }
        }
    }

    private async void OnHeartbeat(object sender, RoutedEventArgs e)
    {
        await RunHeartbeatAsync();
    }

    public async Task RunHeartbeatAsync()
    {
        var licenseId = string.IsNullOrWhiteSpace(_viewModel.LicenseId)
            ? null
            : _viewModel.LicenseId.Trim();

        if (string.IsNullOrWhiteSpace(licenseId))
        {
            _viewModel.Status = "No license ID available. Activate first.";
            return;
        }

        _viewModel.Status = "Heartbeat...";
        LicensingClient client;
        try
        {
            client = _licensingClientFactory.Create(_viewModel.ServiceUrl);
        }
        catch (Exception ex)
        {
            _viewModel.Status = ex.Message;
            return;
        }

        var request = new HeartbeatRequest(licenseId, _viewModel.DeviceId.Trim());
        var response = await client.HeartbeatAsync(request);
        if (response is null)
        {
            _viewModel.Status = "Heartbeat failed: network or server error.";
            return;
        }

        if (!response.Success)
        {
            _viewModel.Status = $"Heartbeat failed: {response.ErrorCode} {response.Message}";
            return;
        }

        UpdateFromResponse(response.Success, response.State, response.ExpiryUtc, response.TrialDaysRemaining, response.PayrollEnabled, response.PayrollExpiryUtc, response.DevicesInUse, response.DevicesAllowed, response.PlanName, response.CompanyAllowance, response.CompanyCountGranted, response.UsersAllowed, response.PayrollIncluded, response.PayrollTier, response.PayrollEmployeeCap);
    }

    private async void OnPing(object sender, RoutedEventArgs e)
    {
        _viewModel.Status = "Pinging...";
        LicensingClient client;
        try
        {
            client = _licensingClientFactory.Create(_viewModel.ServiceUrl);
        }
        catch (Exception ex)
        {
            _viewModel.Status = ex.Message;
            return;
        }

        var ok = await client.PingAsync();
        _viewModel.ServiceStatus = ok ? "Reachable" : "Unreachable";
        _viewModel.Status = ok ? "Service reachable" : "Service unreachable";
    }

    private void OnPayrollToggled(object sender, RoutedEventArgs e)
    {
        if (PayrollCheck.IsChecked != true)
        {
            _viewModel.PayrollTier = string.Empty;
            _viewModel.PayrollKey = string.Empty;
        }
    }

    private void UpdateFromResponse(bool success, LicenseState state, DateTimeOffset expiry, int trialDays, bool payrollEnabled, DateTimeOffset? payrollExpiry, int devicesInUse, int devicesAllowed, string planName, int companyAllowance, int companyCountGranted, int usersAllowed, bool payrollIncluded, string? payrollTier, int? payrollCap)
    {
        var trialNote = trialDays > 0 ? $"Trial {trialDays}d left" : "Paid";
        var payrollNote = payrollEnabled ? $"Payroll {(payrollExpiry.HasValue ? $"until {payrollExpiry:u}" : "on")}" : "Payroll off";
        var capNote = payrollTier != null ? $", {payrollTier} cap {(payrollCap.HasValue ? payrollCap.Value.ToString() : "unlimited")}" : string.Empty;
        var status = $"{(success ? "OK" : "Error")}. {trialNote}. State={state}. Expires={expiry:u}. Devices {devicesInUse}/{devicesAllowed}. Plan={planName}, Companies {companyCountGranted}/{companyAllowance}, Users {usersAllowed}, PayrollIncluded={(payrollIncluded ? "yes" : "no")} {payrollNote}{capNote}.";
        _viewModel.Status = status;
        _viewModel.LicenseSummary = status;
        var daysToExpiry = (expiry - DateTimeOffset.UtcNow).TotalDays;
        _viewModel.ExpiryWarning = daysToExpiry <= 7
            ? $"License expires on {expiry:u} (in {(int)Math.Ceiling(daysToExpiry)} days). State={state}."
            : $"License expires on {expiry:u}. State={state}.";
        _viewModel.ExpiryIsNear = daysToExpiry <= 7;
        _viewModel.PlanName = planName;
        _viewModel.ExpiryUtc = expiry.ToUniversalTime().ToString("u");

        var licensed = success && state != LicenseState.Revoked && state != LicenseState.Expired;
        _viewModel.IsLicensed = licensed;
        ActivateButton.IsEnabled = !licensed;
        ProductKeyBox.IsEnabled = !licensed;
        CustomerNumberBox.IsEnabled = !licensed;
        DeviceIdBox.IsEnabled = !licensed;
    }

    private void OnOpenApp(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.IsLicensed)
        {
            _viewModel.Status = "Activate or refresh license first.";
            return;
        }

        var dash = new DashboardWindow(_viewModel)
        {
            Owner = this
        };

        dash.Show();
        Hide();

        dash.Closed += (_, _) => Show();
    }

    private void OnCopyLicenseInfo(object sender, RoutedEventArgs e)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"License ID: {_viewModel.LicenseId}");
        sb.AppendLine($"Product Key: {_viewModel.ProductKey}");
        sb.AppendLine($"Customer Number: {_viewModel.CustomerNumber}");
        sb.AppendLine($"Device ID: {_viewModel.DeviceId}");
        sb.AppendLine($"Service URL: {_viewModel.ServiceUrl}");
        sb.AppendLine($"Plan: {_viewModel.PlanName} ({_viewModel.PlanCode})");
        sb.AppendLine($"Expiry: {_viewModel.ExpiryWarning}");
        sb.AppendLine($"Status: {_viewModel.Status}");
        Clipboard.SetText(sb.ToString());
    }
}
