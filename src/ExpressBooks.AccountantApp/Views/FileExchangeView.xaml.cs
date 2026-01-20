using System.Windows;
using System.Windows.Controls;
using ExpressBooks.AccountantApp.ViewModels;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class FileExchangeView : UserControl
    {
        public FileExchangeView()
        {
            InitializeComponent();
            DataContext = App.Current.MainWindow is MainWindow mw ? new FileExchangeViewModel() : null;
        }

        private void UploadFile_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is FileExchangeViewModel vm)
            {
                var fileName = UploadFileNameBox.Text.Trim();
                var uploadedBy = UploadByBox.Text.Trim();
                var sizeText = UploadSizeBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(uploadedBy) || !long.TryParse(sizeText, out var size))
                {
                    MessageBox.Show("Please enter valid file name, uploader, and size.", "Upload File", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                vm.UploadFile(fileName, uploadedBy, size);
                UploadFileNameBox.Text = "";
                UploadByBox.Text = "";
                UploadSizeBox.Text = "";
            }
        }

        private void DeleteFile_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is FileExchangeViewModel vm)
            {
                if (sender is Button btn && btn.CommandParameter is FileTransferInfo file)
                {
                    vm.RemoveFile(file);
                }
            }
        }
    }
}
