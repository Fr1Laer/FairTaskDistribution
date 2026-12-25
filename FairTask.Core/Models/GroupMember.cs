using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;

namespace FairTask.Core.Models;

public class GroupMember : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;

    private int _workloadHours;
    private int _workloadScore;

    /// <summary>
    /// Liikme koormus mittevalminud (mitte mustand) ülesannetest:
    /// hinnatud tundide summa. Väärtuse värskendab vaatemodel pärast
    /// igat jaotust või ülesande muudatust. Andmebaasi ei salvestata:
    /// näitaja arvutatakse alati ülesannete hetkeseisust.
    /// </summary>
    [NotMapped]
    public int WorkloadHours
    {
        get => _workloadHours;
        set { _workloadHours = value; OnPropertyChanged(); }
    }

    /// <summary>
    /// Liikme koormus raskekalduga: ülesannete skooride summa, kus
    /// skoor = tunnid × raskuskaal. Jaotusalgorithm tasakaalustab
    /// just seda väärtust, mitte tooreid tunde.
    /// </summary>
    [NotMapped]
    public int WorkloadScore
    {
        get => _workloadScore;
        set { _workloadScore = value; OnPropertyChanged(); }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}