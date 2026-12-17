using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace ChessTournamentManager.WPF.Converters;

/// <summary>Visible only when every bound value is true (used with a MultiBinding).</summary>
public class BothTrueToVisibilityConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.All(v => v is true) ? Visibility.Visible : Visibility.Collapsed;

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
