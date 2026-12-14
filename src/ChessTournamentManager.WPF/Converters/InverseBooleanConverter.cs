using System.Globalization;
using System.Windows.Data;

namespace ChessTournamentManager.WPF.Converters;

/// <summary>
/// Turns true into false and false into true. Used for example to bind
/// TextBox.IsReadOnly to the view model's IsEditable property.
/// </summary>
public class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool flag ? !flag : value;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool flag ? !flag : value;
    }
}
