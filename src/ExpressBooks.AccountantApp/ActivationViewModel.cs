
using ExpressBooks.Shared.UI;
using ExpressBooks.AccountantApp;

public class ActivationViewModel : ViewModelBase
{
    // Company selection for dashboard
    private List<CompanyInfo> _companies = new();
    public List<CompanyInfo> Companies
    {
        get => _companies;
        set => SetProperty(ref _companies, value);
    }

    private string? _selectedCompanyId;
    public string? SelectedCompanyId
    {
        get => _selectedCompanyId;
        set => SetProperty(ref _selectedCompanyId, value);
    }

    // Dashboard module properties
    private string _lastImport = "N/A";
    private string _lastExport = "N/A";
    private string _lastReview = "N/A";
    private int _companyCount = 0;
    private int _pendingReviews = 0;

    public string LastImport
    {
        get => _lastImport;
        set => SetProperty(ref _lastImport, value);
    }

    private string _deviceId = string.Empty;
    public string DeviceId
    {
        get => _deviceId;
        set => SetProperty(ref _deviceId, value);
    }

    private string _licenseId = string.Empty;
    public string LicenseId
    {
        get => _licenseId;
        set => SetProperty(ref _licenseId, value);
    }

    private string _status = string.Empty;
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    private string _planText = string.Empty;
    public string PlanText
    {
        get => _planText;
        set => SetProperty(ref _planText, value);
    }

    private string _lastChecked = string.Empty;
    public string LastChecked
    {
        get => _lastChecked;
        set => SetProperty(ref _lastChecked, value);
    }

    private string _serviceStatus = string.Empty;
    public string ServiceStatus
    {
        get => _serviceStatus;
        set => SetProperty(ref _serviceStatus, value);
    }

    private string _licenseSummary = string.Empty;
    public string LicenseSummary
    {
        get => _licenseSummary;
        set => SetProperty(ref _licenseSummary, value);
    }

    private string _expiryWarning = string.Empty;
    public string ExpiryWarning
    {
        get => _expiryWarning;
        set => SetProperty(ref _expiryWarning, value);
    }

    private bool _isLicensed = false;
    public bool IsLicensed
    {
        get => _isLicensed;
        set => SetProperty(ref _isLicensed, value);
    }

    private bool _expiryIsNear = false;
    public bool ExpiryIsNear
    {
        get => _expiryIsNear;
        set => SetProperty(ref _expiryIsNear, value);
    }

    private string _transferInboxSummary = string.Empty;
    public string TransferInboxSummary
    {
        get => _transferInboxSummary;
        set => SetProperty(ref _transferInboxSummary, value);
    }

    private string _transferOutgoingSummary = string.Empty;
    public string TransferOutgoingSummary
    {
        get => _transferOutgoingSummary;
        set => SetProperty(ref _transferOutgoingSummary, value);
    }
}
// File intentionally left blank. Shared ActivationViewModel is now in ExpressBooks.Shared.UI.
