using ExpressBooks.Shared.UI;

namespace ExpressBooks.ClientApp;

public class ActivationViewModel : ViewModelBase
{
    // Dashboard module properties
    private string _lastActivation = "N/A";
    private string _lastExport = "N/A";
    private string _lastHeartbeat = "N/A";
    private string _lastPing = "N/A";
    private string _serviceError = string.Empty;

    public string LastActivation
    {
        get => _lastActivation;
        set => SetProperty(ref _lastActivation, value);
    }

    public string LastExport
    {
        get => _lastExport;
        set => SetProperty(ref _lastExport, value);
    }

    public string LastHeartbeat
    {
        get => _lastHeartbeat;
        set => SetProperty(ref _lastHeartbeat, value);
    }

    public string LastPing
    {
        get => _lastPing;
        set => SetProperty(ref _lastPing, value);
    }

    public string ServiceError
    {
        get => _serviceError;
        set => SetProperty(ref _serviceError, value);
    }
    private string _serviceUrl = string.Empty;
    private string _productKey = string.Empty;
    private string _customerNumber = string.Empty;
    private string _deviceId = string.Empty;
    private string _payrollKey = string.Empty;
    private string _licenseId = string.Empty;
    private string _status = string.Empty;
    private string _planCode = "SMB1";
    private string _payrollTier = string.Empty;
    private bool _payrollRequested;
    private bool _isLicensed;
    private string _serviceStatus = "Not checked";
    private string _expiryWarning = string.Empty;
    private string _licenseSummary = string.Empty;
    private bool _expiryIsNear;
    private string _planName = string.Empty;
    private string _expiryUtc = string.Empty;

    public string ServiceUrl
    {
        get => _serviceUrl;
        set => SetProperty(ref _serviceUrl, value);
    }

    public string ProductKey
    {
        get => _productKey;
        set => SetProperty(ref _productKey, value);
    }

    public string CustomerNumber
    {
        get => _customerNumber;
        set => SetProperty(ref _customerNumber, value);
    }

    public string DeviceId
    {
        get => _deviceId;
        set => SetProperty(ref _deviceId, value);
    }

    public string PayrollKey
    {
        get => _payrollKey;
        set => SetProperty(ref _payrollKey, value);
    }

    public string LicenseId
    {
        get => _licenseId;
        set => SetProperty(ref _licenseId, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string PlanCode
    {
        get => _planCode;
        set => SetProperty(ref _planCode, value);
    }

    public string PayrollTier
    {
        get => _payrollTier;
        set => SetProperty(ref _payrollTier, value);
    }

    public bool PayrollRequested
    {
        get => _payrollRequested;
        set => SetProperty(ref _payrollRequested, value);
    }

    public bool IsLicensed
    {
        get => _isLicensed;
        set => SetProperty(ref _isLicensed, value);
    }

    public string ServiceStatus
    {
        get => _serviceStatus;
        set => SetProperty(ref _serviceStatus, value);
    }

    public string ExpiryWarning
    {
        get => _expiryWarning;
        set => SetProperty(ref _expiryWarning, value);
    }

    public string LicenseSummary
    {
        get => _licenseSummary;
        set => SetProperty(ref _licenseSummary, value);
    }

    public bool ExpiryIsNear
    {
        get => _expiryIsNear;
        set => SetProperty(ref _expiryIsNear, value);
    }

    public string PlanName
    {
        get => _planName;
        set => SetProperty(ref _planName, value);
    }

    public string ExpiryUtc
    {
        get => _expiryUtc;
        set => SetProperty(ref _expiryUtc, value);
    }
}
// File intentionally left blank. Shared ActivationViewModel is now in ExpressBooks.Shared.UI.
