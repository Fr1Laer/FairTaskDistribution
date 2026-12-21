using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FairTask.Core.Models;

public class ProjectGroup : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private ParentTask? _parentTask;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public ObservableCollection<GroupMember> Members { get; } = [];

    public ParentTask? ParentTask
    {
        get => _parentTask;
        set { _parentTask = value; OnPropertyChanged(); }
    }

    public ObservableCollection<ProjectTask> Tasks { get; } = [];

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}