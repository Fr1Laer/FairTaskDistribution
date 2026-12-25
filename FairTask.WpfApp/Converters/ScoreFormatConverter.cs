using System.Globalization;
using System.Windows.Data;
using FairTask.WpfApp.Properties;

namespace FairTask.WpfApp.Converters;

/// <summary>
/// Vormindab liikme skoorikoormuse lokaalselt (nt "78 punkti").
/// </summary>
public sealed class ScoreFormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? string.Empty : string.Format(culture, Strings.MemberScoreFormat, value);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}