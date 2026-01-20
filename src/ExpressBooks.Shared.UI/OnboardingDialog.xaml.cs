using System.Windows;

namespace ExpressBooks.Shared.UI
{
    public partial class OnboardingDialog : Window, System.ComponentModel.INotifyPropertyChanged
    {

        private int _step = 0;
        public int Step { get => _step; set { _step = value; OnPropertyChanged(nameof(Step)); OnPropertyChanged(nameof(IsBackVisible)); OnPropertyChanged(nameof(IsNextVisible)); OnPropertyChanged(nameof(IsFinishVisible)); } }

        public bool IsBackVisible => Step > 0 && Step < 5;
        public bool IsNextVisible => Step < 4;
        public bool IsFinishVisible => Step == 4;

        // Backing fields for onboarding data
        public string CompanyName { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string BusinessType { get; set; } = string.Empty;
        public string FileLocation { get; set; } = string.Empty;
        public string LicenseKey { get; set; } = string.Empty;

        public OnboardingDialog()
        {
            DataContext = this;
            InitializeComponent();
        }



        private void OnBackClick(object sender, RoutedEventArgs e)
        {
            SaveStepData();
            if (Step > 0) Step--;
            LoadStepData();
        }

        private void OnNextClick(object sender, RoutedEventArgs e)
        {
            SaveStepData();
            // Validate current step before proceeding
            if (!ValidateStep(Step)) return;
            if (Step < 4) Step++;
            LoadStepData();
        }

        private void OnFinishClick(object sender, RoutedEventArgs e)
        {
            SaveStepData();
            if (!ValidateStep(Step)) return;
            DialogResult = true;
            Close();
        }


        // Save data from current step's controls to backing fields
        private void SaveStepData()
        {
            if (Step == 1) // Company Info step
            {
                var companyNameBox = FindName("CompanyNameBox") as System.Windows.Controls.TextBox;
                var ownerNameBox = FindName("OwnerNameBox") as System.Windows.Controls.TextBox;
                var businessTypeBox = FindName("BusinessTypeBox") as System.Windows.Controls.TextBox;
                if (companyNameBox != null) CompanyName = companyNameBox.Text;
                if (ownerNameBox != null) OwnerName = ownerNameBox.Text;
                if (businessTypeBox != null) BusinessType = businessTypeBox.Text;
            }
            if (Step == 2) // File Location step
            {
                var fileLocationBox = FindName("FileLocationBox") as System.Windows.Controls.TextBox;
                if (fileLocationBox != null) FileLocation = fileLocationBox.Text;
            }
            if (Step == 3) // License step
            {
                var licenseKeyBox = FindName("LicenseKeyBox") as System.Windows.Controls.TextBox;
                if (licenseKeyBox != null) LicenseKey = licenseKeyBox.Text;
            }
        }

        // Load data from backing fields to current step's controls
        private void LoadStepData()
        {
            if (Step == 1)
            {
                var companyNameBox = FindName("CompanyNameBox") as System.Windows.Controls.TextBox;
                var ownerNameBox = FindName("OwnerNameBox") as System.Windows.Controls.TextBox;
                var businessTypeBox = FindName("BusinessTypeBox") as System.Windows.Controls.TextBox;
                if (companyNameBox != null) companyNameBox.Text = CompanyName;
                if (ownerNameBox != null) ownerNameBox.Text = OwnerName;
                if (businessTypeBox != null) businessTypeBox.Text = BusinessType;
            }
            if (Step == 2)
            {
                var fileLocationBox = FindName("FileLocationBox") as System.Windows.Controls.TextBox;
                if (fileLocationBox != null) fileLocationBox.Text = FileLocation;
            }
            if (Step == 3)
            {
                var licenseKeyBox = FindName("LicenseKeyBox") as System.Windows.Controls.TextBox;
                if (licenseKeyBox != null) licenseKeyBox.Text = LicenseKey;
            }
        }

        // Validation for each step
        private bool ValidateStep(int step)
        {
            if (step == 1)
            {
                if (string.IsNullOrWhiteSpace(CompanyName))
                {
                    MessageBox.Show("Please enter a company name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                if (string.IsNullOrWhiteSpace(OwnerName))
                {
                    MessageBox.Show("Please enter the owner's name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
                if (string.IsNullOrWhiteSpace(BusinessType))
                {
                    MessageBox.Show("Please enter the business type.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            if (step == 2)
            {
                if (string.IsNullOrWhiteSpace(FileLocation))
                {
                    MessageBox.Show("Please choose a file location for your company.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            // License step is optional (can skip for trial)
            return true;
        }

        // Handler for file location browse
        private void OnBrowseFileLocation(object sender, RoutedEventArgs e)
        {
            var dlg = new System.Windows.Forms.FolderBrowserDialog();
            var res = dlg.ShowDialog();
            if (res == System.Windows.Forms.DialogResult.OK)
            {
                var fileLocationBox = FindName("FileLocationBox") as System.Windows.Controls.TextBox;
                if (fileLocationBox != null) fileLocationBox.Text = dlg.SelectedPath;
                FileLocation = dlg.SelectedPath;
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}
