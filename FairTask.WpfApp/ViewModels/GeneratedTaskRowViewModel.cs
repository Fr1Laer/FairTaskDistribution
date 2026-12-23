using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FairTask.Core.Models;
using FairTask.Core.Services;

namespace FairTask.WpfApp.ViewModels;

/// <summary>
/// Rea mudel generatsiooni aknas. Iga rida vastab ühele
/// ProjectTask-mustandile: väljade muudatused kirjutatakse kohe
/// mustandile, seega säilivad need ka pärast akna sulgemist
/// ja rakenduse taaskäivitamist.
/// </summary>
public sealed class GeneratedTaskRowViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly ProjectTask _task;
    private readonly Action _onChanged;
    private bool _isSelected = true;
    private string _hoursText;

    public GeneratedTaskRowViewModel(ProjectTask task, Action onChanged, Action onDelete)
    {
        _task = task;
        _onChanged = onChanged;
        _hoursText = task.EstimatedHours.ToString();
        DeleteCommand = new RelayCommand(onDelete);
    }

    public static TaskDifficulty[] DifficultyOptions { get; } = [TaskDifficulty.Easy, TaskDifficulty.Medium, TaskDifficulty.Hard];

    /// <summary>Mustand, mida see rida esindab.</summary>
    public ProjectTask Task => _task;

    /// <summary>Kastikes, millega mustandi heaks kiita.</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public ICommand DeleteCommand { get; }

    public string Name
    {
        get => _task.Name;
        set { _task.Name = value; _onChanged(); OnPropertyChanged(); }
    }

    public string Description
    {
        get => _task.Description;
        set { _task.Description = value; _onChanged(); OnPropertyChanged(); }
    }

    public TaskDifficulty Difficulty
    {
        get => _task.Difficulty ?? TaskDifficulty.Medium;
        set { _task.Difficulty = value; _onChanged(); OnPropertyChanged(); }
    }

    public string HoursText
    {
        get => _hoursText;
        set
        {
            _hoursText = value;
            // Kirjutame mustandile ainult siis, kui sisend on kehtiv positiivne täisarv.
            if (int.TryParse(value, out var hours) && hours > 0)
            {
                _task.EstimatedHours = hours;
                _onChanged();
            }
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}