using System.Globalization;
using System.Windows.Data;

namespace ChessTournamentManager.WPF.Converters;

/// <summary>
/// Shows the converter parameter (for example "Yes") when the value is true,
/// and nothing when it is false. Used for read-only yes/no columns.
/// </summary>
public class BooleanToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? parameter?.ToString() ?? "Yes" : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException("This converter is only used for display.");
    }
}
