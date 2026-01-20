using System.Collections.Generic;

namespace ExpressBooks.Shared.UI;

public class ActivationViewModel : ViewModelBase
{
    // Company selection for dashboard (optional for SMB)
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

    // Dashboard module properties (union of both apps)
    public string LastImport { get => _lastImport; set => SetProperty(ref _lastImport, value); }
    private string _lastImport = "N/A";
    public string LastExport { get => _lastExport; set => SetProperty(ref _lastExport, value); }
    private string _lastExport = "N/A";
    public string LastReview { get => _lastReview; set => SetProperty(ref _lastReview, value); }
    private string _lastReview = "N/A";
    public int CompanyCount { get => _companyCount; set => SetProperty(ref _companyCount, value); }
    private int _companyCount = 0;
    public int PendingReviews { get => _pendingReviews; set => SetProperty(ref _pendingReviews, value); }
    private int _pendingReviews = 0;
    public string LastActivation { get => _lastActivation; set => SetProperty(ref _lastActivation, value); }
    private string _lastActivation = "N/A";
    public string LastHeartbeat { get => _lastHeartbeat; set => SetProperty(ref _lastHeartbeat, value); }
    private string _lastHeartbeat = "N/A";
    public string LastPing { get => _lastPing; set => SetProperty(ref _lastPing, value); }
    private string _lastPing = "N/A";
    public string ServiceError { get => _serviceError; set => SetProperty(ref _serviceError, value); }
    private string _serviceError = string.Empty;

    // Licensing and activation properties
    public string ServiceUrl { get => _serviceUrl; set => SetProperty(ref _serviceUrl, value); }
    private string _serviceUrl = string.Empty;
    public string ProductKey { get => _productKey; set => SetProperty(ref _productKey, value); }
    private string _productKey = string.Empty;
    public string CustomerNumber { get => _customerNumber; set => SetProperty(ref _customerNumber, value); }
    private string _customerNumber = string.Empty;
    public string DeviceId { get => _deviceId; set => SetProperty(ref _deviceId, value); }
    private string _deviceId = string.Empty;
    public string PayrollKey { get => _payrollKey; set => SetProperty(ref _payrollKey, value); }
    private string _payrollKey = string.Empty;
    public string LicenseId { get => _licenseId; set => SetProperty(ref _licenseId, value); }
    private string _licenseId = string.Empty;
    public string Status { get => _status; set => SetProperty(ref _status, value); }
    private string _status = string.Empty;
    public string PlanCode { get => _planCode; set => SetProperty(ref _planCode, value); }
    private string _planCode = "SMB1";
    public string PayrollTier { get => _payrollTier; set => SetProperty(ref _payrollTier, value); }
    private string _payrollTier = string.Empty;
    public bool PayrollRequested { get => _payrollRequested; set => SetProperty(ref _payrollRequested, value); }
    private bool _payrollRequested;
    public bool IsLicensed { get => _isLicensed; set => SetProperty(ref _isLicensed, value); }
    private bool _isLicensed;
    public string ServiceStatus { get => _serviceStatus; set => SetProperty(ref _serviceStatus, value); }
    private string _serviceStatus = "Not checked";
    public string ExpiryWarning { get => _expiryWarning; set => SetProperty(ref _expiryWarning, value); }
    private string _expiryWarning = string.Empty;
    public string LicenseSummary { get => _licenseSummary; set => SetProperty(ref _licenseSummary, value); }
    private string _licenseSummary = string.Empty;
    public bool ExpiryIsNear { get => _expiryIsNear; set => SetProperty(ref _expiryIsNear, value); }
    private bool _expiryIsNear;
    public string PlanName { get => _planName; set => SetProperty(ref _planName, value); }
    private string _planName = string.Empty;
    public string ExpiryUtc { get => _expiryUtc; set => SetProperty(ref _expiryUtc, value); }
    private string _expiryUtc = string.Empty;
    public string PlanText { get => _planText; set => SetProperty(ref _planText, value); }
    private string _planText = string.Empty;
    public string LastChecked { get => _lastChecked; set => SetProperty(ref _lastChecked, value); }
    private string _lastChecked = string.Empty;
    public string TransferInboxSummary { get => _transferInboxSummary; set => SetProperty(ref _transferInboxSummary, value); }
    private string _transferInboxSummary = string.Empty;
    public string TransferOutgoingSummary { get => _transferOutgoingSummary; set => SetProperty(ref _transferOutgoingSummary, value); }
    private string _transferOutgoingSummary = string.Empty;
}
