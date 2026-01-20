using ExpressBooks.Shared.UI;

namespace ExpressBooks.AccountantApp.ViewModels
{
    /// <summary>
    /// ViewModel for activation and dashboard company selection.
    /// </summary>
    public class ActivationViewModel : ViewModelBase
    {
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

        private string _lastImport = "N/A";
        public string LastImport
        {
            get => _lastImport;
            set => SetProperty(ref _lastImport, value);
        }

        private string _lastExport = "N/A";
        public string LastExport
        {
            get => _lastExport;
            set => SetProperty(ref _lastExport, value);
        }

        private string _lastReview = "N/A";
        public string LastReview
        {
            get => _lastReview;
            set => SetProperty(ref _lastReview, value);
        }

        private int _companyCount = 0;
        public int CompanyCount
        {
            get => _companyCount;
            set => SetProperty(ref _companyCount, value);
        }

        private int _pendingReviews = 0;
        public int PendingReviews
        {
            get => _pendingReviews;
            set => SetProperty(ref _pendingReviews, value);
        }
    }
}
