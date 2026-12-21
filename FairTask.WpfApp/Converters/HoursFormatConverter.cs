using System.Globalization;
using System.Windows.Data;
using FairTask.WpfApp.Properties;

namespace FairTask.WpfApp.Converters;

public sealed class HoursFormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? string.Empty : string.Format(culture, Strings.TaskHoursFormat, value);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}