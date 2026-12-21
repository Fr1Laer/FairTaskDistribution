using System.Globalization;
using System.Windows.Data;

namespace FairTask.WpfApp.Converters;

/// <summary>
/// Arvutab nimekirja maksimaalse kõrguse ülekaetu aknas: võtab ümbritseva ala kõrguse
/// ja lahutab sellest ülejäänud elementide (pealkiri, nupud, vahemikud) fikseeritud kõrguse,
/// et nimekiri mahuks alati ekraanile.
/// </summary>
public sealed class ScrollAreaHeightConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var areaHeight = value is double d ? d : 0.0;
        var chrome = parameter is string s && double.TryParse(s, NumberStyles.Any, culture, out var p) ? p : 240.0;
        return Math.Max(140.0, areaHeight - chrome);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}