using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ExpressBooks.Shared.UI
{
    public class StepToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            int step = value is int i ? i : 0;
            int target = parameter != null ? System.Convert.ToInt32(parameter) : 0;
            return step == target ? Visibility.Visible : Visibility.Collapsed;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }
}
