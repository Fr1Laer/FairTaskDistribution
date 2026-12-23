using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FairTask.Core.Models;

public class ProjectTask : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private TaskStatus _status = TaskStatus.NotStarted;
    private Guid? _assignedMemberId;
    private bool _isDraft;

    public Guid Id { get; } = Guid.NewGuid();

    private string _name = string.Empty;
    private string _description = string.Empty;
    private TaskDifficulty? _difficulty;
    private int _estimatedHours;

    /// <summary>Ülesande pealkiri. Teavitab vaateid muudatustest, et
    /// nimekiri värskenduks kohe pärast redigeerimist.</summary>
    public string Name
    {
        get => _name;
        set { _name = value; OnPropertyChanged(); }
    }

    public string Description
    {
        get => _description;
        set { _description = value; OnPropertyChanged(); }
    }

    public TaskDifficulty? Difficulty
    {
        get => _difficulty;
        set { _difficulty = value; OnPropertyChanged(); }
    }

    public int EstimatedHours
    {
        get => _estimatedHours;
        set { _estimatedHours = value; OnPropertyChanged(); }
    }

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

    /// <summary>
    /// Mustand, mille AI genereeris ja kasutaja veel ei ole heaks kiitnud.
    /// Mustandeid kuvatakse ülesannete nimekirjas tavaliste ülesannetena,
    /// kuid neid ei jagata liikmete vahel, kuni kasutaja need heaks
    /// kiidab; kuni selle hetkeni säilivad nad andmebaasis ka pärast
    /// rakenduse sulgemist.
    /// </summary>
    public bool IsDraft
    {
        get => _isDraft;
        set { _isDraft = value; OnPropertyChanged(); }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}