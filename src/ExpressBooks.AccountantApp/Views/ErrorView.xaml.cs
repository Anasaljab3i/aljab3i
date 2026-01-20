using System.Windows.Controls;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class ErrorView : UserControl
    {
        public ErrorView()
        {
            InitializeComponent();
            MessageText.Text = string.Empty;
        }

        public ErrorView(string message)
        {
            InitializeComponent();
            MessageText.Text = message;
        }
    }
}
