using System.Text;
using System.Windows;

namespace ExpressBooks.ClientApp;

public partial class DashboardWindow : Window
{
    private readonly ActivationViewModel _viewModel;

    public DashboardWindow(ActivationViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        // Stub demo data for dashboard modules
        _viewModel.LastActivation = "2026-01-10";
        _viewModel.LastExport = "2026-01-12";
        _viewModel.LastHeartbeat = "2026-01-17";
        _viewModel.LastPing = "2026-01-17";
        _viewModel.ServiceError = "";
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void OnHeartbeat(object sender, RoutedEventArgs e)
    {
        if (Owner is MainWindow main)
        {
            await main.RunHeartbeatAsync();
        }
    }

    private void OnOpenActivation(object sender, RoutedEventArgs e)
    {
        if (Owner != null)
        {
            Owner.Show();
        }
        Close();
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
