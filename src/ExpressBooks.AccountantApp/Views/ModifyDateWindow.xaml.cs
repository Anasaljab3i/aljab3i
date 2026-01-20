using System;
using System.Windows;

namespace ExpressBooks.AccountantApp.Views
{
    public partial class ModifyDateWindow : Window
    {
        public ModifyDateWindow()
        {
            InitializeComponent();
            SelectedDate = string.Empty;
        }

        public string SelectedDate { get; private set; }
        public ModifyDateWindow(string currentDate)
        {
            InitializeComponent();
            SelectedDate = string.Empty;
            // parse US date if possible
            if (DateTime.TryParse(currentDate, out var dt)) DatePicker.SelectedDate = dt;
        }

        private void OnCancel(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
        private void OnOk(object sender, RoutedEventArgs e)
        {
            if (DatePicker.SelectedDate == null) { MessageBox.Show("Pick a date.", "Modify Date", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            SelectedDate = DatePicker.SelectedDate.Value.ToString("MM/dd/yyyy");
            DialogResult = true; Close();
        }
    }
}
