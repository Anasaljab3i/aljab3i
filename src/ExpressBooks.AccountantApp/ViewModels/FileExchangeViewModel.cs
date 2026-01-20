using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class FileExchangeViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<FileTransferInfo> Files { get; } = new()
        {
            new FileTransferInfo { FileName = "Q1_Report.pdf", UploadedBy = "John Doe", UploadedAt = DateTime.Today.AddDays(-2), Size = 1024 * 1024, Status = "Available" },
            new FileTransferInfo { FileName = "Payroll_Jan.xlsx", UploadedBy = "Alice Smith", UploadedAt = DateTime.Today.AddDays(-5), Size = 512 * 1024, Status = "Downloaded" }
        };

        public void UploadFile(string fileName, string uploadedBy, long size)
        {
            Files.Add(new FileTransferInfo { FileName = fileName, UploadedBy = uploadedBy, UploadedAt = DateTime.Now, Size = size, Status = "Available" });
        }

        public void RemoveFile(FileTransferInfo file)
        {
            if (Files.Contains(file)) Files.Remove(file);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class FileTransferInfo
    {
        public string FileName { get; set; } = string.Empty;
        public string UploadedBy { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public long Size { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
