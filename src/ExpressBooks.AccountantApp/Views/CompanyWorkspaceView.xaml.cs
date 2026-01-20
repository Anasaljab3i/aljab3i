using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class CompanyWorkspaceView : UserControl
    {
        public CompanyWorkspaceView()
        {
            InitializeComponent();
            CompanyTitle.Text = "Company";
        }

        public System.Windows.Controls.TabControl WorkspaceTabs => this.WorkspaceTabsControl;

        public CompanyWorkspaceView(string companyId, string companyName)
        {
            InitializeComponent();
            CompanyTitle.Text = companyName ?? "Company";
        }
    }
}