using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FairTask.Core.Models;

public class ProjectTask : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private TaskStatus _status = TaskStatus.NotStarted;
    private Guid? _assignedMemberId;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskDifficulty? Difficulty { get; set; }
    public int EstimatedHours { get; set; }

    public TaskStatus Status
    {
        get => _status;
        set { _status = value; OnPropertyChanged(); }
    }

    /// <summary>
    /// Liige, kellele ülesanne on antud. Null tähendab, et ülesanne
    /// ei ole jagatud (näiteks kui rühmas ei ole liikmeid).
    /// </summary>
    public Guid? AssignedMemberId
    {
        get => _assignedMemberId;
        set { _assignedMemberId = value; OnPropertyChanged(); }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}