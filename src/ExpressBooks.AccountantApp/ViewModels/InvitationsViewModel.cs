using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ExpressBooks.AccountantApp.ViewModels
{
    public class InvitationsViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<InvitationInfo> Invitations { get; } = new()
        {
            new InvitationInfo { Email = "client1@acme.com", Role = "Client", SentAt = DateTime.Today.AddDays(-2), Status = "Pending" },
            new InvitationInfo { Email = "staff@firm.com", Role = "Staff", SentAt = DateTime.Today.AddDays(-1), Status = "Accepted" }
        };

        public void SendInvitation(string email, string role)
        {
            Invitations.Add(new InvitationInfo { Email = email, Role = role, SentAt = DateTime.Now, Status = "Pending" });
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class InvitationInfo
    {
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
