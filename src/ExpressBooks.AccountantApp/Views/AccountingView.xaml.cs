using System.Windows.Controls;
using Microsoft.Win32;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class AccountingView : UserControl
    {
        public AccountingView()
        {
            InitializeComponent();
            // default
            AccountingContent.Content = new ChartOfAccountsView();
        }

        private void OnChart(object sender, System.Windows.RoutedEventArgs e)
        {
            AccountingContent.Content = new ChartOfAccountsView();
        }

        private void OnBanks(object sender, System.Windows.RoutedEventArgs e)
        {
            AccountingContent.Content = new BankAccountsView();
        }

        private void OnImportCsv(object sender, System.Windows.RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "CSV Files|*.csv|All Files|*.*";
            if (dlg.ShowDialog() == true)
            {
                var file = dlg.FileName;
                if (string.IsNullOrWhiteSpace(file) || !System.IO.File.Exists(file))
                {
                    System.Windows.MessageBox.Show("No CSV file selected or file not found.", "Import CSV", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    return;
                }

                // Show preview first
                var preview = new BankImportPreviewWindow(file);
                if (preview.ShowDialog() == true)
                {
                    var view = new BankAccountsView(null);
                    if (preview.Tag as string == "batch")
                    {
                        view.ImportCsvWithBatch(file);
                    }
                    else
                    {
                        // simple import without batch
                        view.ImportCsv(file, null);
                    }
                    AccountingContent.Content = view;
                }
            }
        }

            private void OnImportPdf(object sender, System.Windows.RoutedEventArgs e)
            {
                var dlg = new OpenFileDialog();
                dlg.Filter = "PDF Files|*.pdf|All Files|*.*";
                if (dlg.ShowDialog() == true)
                {
                    var pdf = dlg.FileName;
                    try
                    {
                        var csv = PdfBankImporter.ExtractPdfToCsv(pdf);
                        if (string.IsNullOrEmpty(csv))
                        {
                            System.Windows.MessageBox.Show("No transactions were extracted from the PDF. Install `pdftotext` or provide a CSV.", "Import PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                            return;
                        }
                        var preview = new BankImportPreviewWindow(csv);
                        if (preview.ShowDialog() == true)
                        {
                            AccountingContent.Content = new BankAccountsView(preview.CsvPath);
                        }
                    }
                    catch (System.Exception ex)
                    {
                        System.Windows.MessageBox.Show($"PDF import failed: {ex.Message}", "Import PDF", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                    }
                }
            }
    }
}
