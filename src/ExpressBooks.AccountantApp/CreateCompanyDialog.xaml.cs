using Microsoft.Win32;
using System.IO;
using System.Windows;

namespace ExpressBooks.AccountantApp
{
	public partial class CreateCompanyDialog : Window
	{
		public string CompanyName => CompanyNameBox.Text.Trim();
		public string OwnerName => OwnerNameBox.Text.Trim();
		public string BusinessType => BusinessTypeBox.Text.Trim();
		public string WorkspaceFolder => FolderBox.Text.Trim();

		public CreateCompanyDialog()
		{
			InitializeComponent();
		}

		private void OnOk(object sender, RoutedEventArgs e)
		{
			if (string.IsNullOrWhiteSpace(CompanyName))
			{
				MessageBox.Show("Please enter a company name.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
				return;
			}

			// create workspace folder if provided
			if (!string.IsNullOrWhiteSpace(WorkspaceFolder))
			{
				try { Directory.CreateDirectory(WorkspaceFolder); } catch { }
			}

			DialogResult = true;
			Close();
		}

		private void OnCancel(object sender, RoutedEventArgs e)
		{
			DialogResult = false;
			Close();
		}

		private void OnBrowse(object sender, RoutedEventArgs e)
		{
			var dlg = new System.Windows.Forms.FolderBrowserDialog();
			var res = dlg.ShowDialog();
			if (res == System.Windows.Forms.DialogResult.OK)
			{
				FolderBox.Text = dlg.SelectedPath;
			}
		}
	}
}
