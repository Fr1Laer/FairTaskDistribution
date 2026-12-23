using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FairTask.WpfApp.Converters;

/// <summary>
/// Kõndib boolean väärtuse Visibility väärtuseks vastupidiselt:
/// true muudab vaate varjatuks (Collapsed), false nähtavaks (Visible).
/// </summary>
public sealed class InverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility.Visible ? false : true;
}