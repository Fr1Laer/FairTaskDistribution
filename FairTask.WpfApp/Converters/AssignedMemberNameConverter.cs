using System.Globalization;
using System.Windows.Data;
using FairTask.Core.Models;
using FairTask.WpfApp.Properties;

namespace FairTask.WpfApp.Converters;

/// <summary>
/// Leiab ülesande täideja nime rühma liikmete nimekirjast.
/// Side väärtused: esimene on ülesande AssignedMemberId (Guid või null),
/// teine on rühma liikmete kogu. Kui liiget ei leitud või ülesanne
/// ei ole jagatud, tagastame "Määramata".
/// </summary>
public sealed class AssignedMemberNameConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not Guid memberId) return Strings.UnassignedLabel;
        if (values[1] is not IEnumerable<GroupMember> members) return Strings.UnassignedLabel;
        return members.FirstOrDefault(m => m.Id == memberId)?.Name ?? Strings.UnassignedLabel;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}