using System.ComponentModel;
using System.Runtime.CompilerServices;
using FairTask.Core.Models;
using FairTask.Core.Services;

namespace FairTask.WpfApp.ViewModels;

public sealed class GeneratedTaskRowViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isSelected = true;
    private string _name;
    private string _description;
    private TaskDifficulty _difficulty;
    private string _hoursText;

    public GeneratedTaskRowViewModel(GeneratedTask task)
    {
        _name = task.Name;
        _description = task.Description;
        _difficulty = task.Difficulty;
        _hoursText = task.EstimatedHours.ToString();
    }

    public static TaskDifficulty[] DifficultyOptions { get; } = [TaskDifficulty.Easy, TaskDifficulty.Medium, TaskDifficulty.Hard];

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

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

    public TaskDifficulty Difficulty
    {
        get => _difficulty;
        set { _difficulty = value; OnPropertyChanged(); }
    }

    public string HoursText
    {
        get => _hoursText;
        set { _hoursText = value; OnPropertyChanged(); }
    }

    public int Hours => int.TryParse(HoursText, out var hours) && hours > 0 ? hours : 1;

    public ProjectTask ToProjectTask() => new()
    {
        Name = Name.Trim(),
        Description = Description.Trim(),
        Difficulty = Difficulty,
        EstimatedHours = Hours
    };

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}