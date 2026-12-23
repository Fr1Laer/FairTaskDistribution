using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows.Data;
using System.Windows.Input;
using FairTask.Core.Data;
using FairTask.Core.Models;
using FairTask.Core.Services;
using FairTask.WpfApp.Configuration;
using FairTask.WpfApp.Properties;
using TaskStatus = FairTask.Core.Models.TaskStatus;

namespace FairTask.WpfApp.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private ProjectGroup? _selectedGroup;
    private GroupMember? _selectedMember;
    private string _newGroupName = string.Empty;
    private string _newMemberName = string.Empty;
    private string _parentTaskName = string.Empty;
    private string _parentTaskDescription = string.Empty;
    private bool _isTaskComposerOpen;
    private bool _isParentTaskEditOpen;
    private string _parentTaskEditName = string.Empty;
    private string _parentTaskEditDescription = string.Empty;
    private bool _isDeleteConfirmOpen;
    private string _deleteConfirmText = string.Empty;
    private Action? _pendingDeleteAction;
    private bool _isGenerationOverlayOpen;
    private ProjectTask? _taskDetails;
    private bool _isTaskDetailsOpen;
    private bool _isGenerating;
    private string _generationStatus = string.Empty;
    private string _regenerationFeedback = string.Empty;
    private bool _isDistributionNoticeOpen;
    private GroupMember? _filteredMember;
    private readonly UserSettings _settings;
    private readonly string _geminiModel;
    private string _settingsApiKeyInput = string.Empty;
    private bool _isApiKeyVisible;
    private bool _isSettingsOpen;
    private int _settingsThemeIndex;

    public ObservableCollection<ProjectGroup> Groups { get; } = [];
    public ObservableCollection<GeneratedTaskRowViewModel> GeneratedTasks { get; } = [];

    private readonly FairTaskRepository _repository;

    public MainViewModel(FairTaskRepository? repository = null)
    {
        _repository = repository ?? new FairTaskRepository();
        foreach (var group in _repository.LoadGroups())
        {
            Groups.Add(group);
        }
        SelectedGroup = Groups.FirstOrDefault();
        _settings = _repository.LoadSettings();
        _geminiModel = AppSettings.Load().Gemini.Model;
        MigrateApiKeyFromConfig();
    }

    /// <summary>
    /// Salvestab kogu praeguse liidese oleku andmebaasi.
    /// </summary>
    private void Save() => _repository.SaveAll(Groups);

    /// <summary>
    /// Jaotab rühma valmimata ülesanded liikmete vahel. Kui rühmas
    /// ei ole ühtegi liiget, teavitame kasutajat hüpikaknaga.
    /// </summary>
    private void DistributeAndNotify(ProjectGroup? group)
    {
        if (group is null) return;
        var result = TaskDistributor.Distribute(group);
        if (result.UnassignedCount > 0) IsDistributionNoticeOpen = true;
        // Jaotus muudab AssignedMemberId väärtusi, seega värskendame
        // filtrit, et uused nimed kuvataks kohe.
        RefreshTaskFilter();
    }

    /// <summary>
    /// Rakendab liigfiltrí praeguse rühma ülesannete nimekiri vaatele.
    /// </summary>
    private void RefreshTaskFilter()
    {
        if (SelectedGroup is null) return;
        var view = CollectionViewSource.GetDefaultView(SelectedGroup.Tasks);
        var filter = FilteredMember;
        view.Filter = obj => filter is null || (obj is ProjectTask task && task.AssignedMemberId == filter.Id);
    }

    /// <summary>
    /// Lülitab ülesannete nimekiri filtrí liikme kaupa: sama liikme
    /// kordamisklõps filter eemaldab.
    /// </summary>
    public void ToggleMemberFilter(GroupMember member) =>
        FilteredMember = FilteredMember?.Id == member.Id ? null : member;

    /// <summary>
    /// Viib ülesande staadiumi ringi: NotStarted -> InProgress -> Completed -> NotStarted.
    /// </summary>
    public void CycleTaskStatus(ProjectTask task)
    {
        task.Status = task.Status switch
        {
            TaskStatus.NotStarted => TaskStatus.InProgress,
            TaskStatus.InProgress => TaskStatus.Completed,
            _ => TaskStatus.NotStarted
        };
        Save();
    }

    /// <summary>
    /// Teema eelistus, mis rakendatakse rakenduse käivitamisel.
    /// </summary>
    public bool DefaultDarkTheme => _settings.DefaultDarkTheme;

    /// <summary>
    /// Tekitatakse, kui kasutaja valis teema, mis rakendatakse kohe.
    /// </summary>
    public event Action<bool>? ThemeChanged;

    public bool IsSettingsOpen { get => _isSettingsOpen; set { _isSettingsOpen = value; OnPropertyChanged(); } }

    /// <summary>API võti redigeerimisväljas seadistuste dialoogis.</summary>
    public string SettingsApiKeyInput
    {
        get => _settingsApiKeyInput;
        set
        {
            _settingsApiKeyInput = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowApiKeyFormatWarning));
        }
    }

    /// <summary>
    /// Gemini võtmed algavad kas "AIza" (vana vorming) või "AQ."
    /// (uus vorming). Hoiatame ainult siis, kui sisend meenutab
    /// tunnistatud teise teenuse võtit (nt OpenAI "sk-"), et vältida
    /// valehäireid Google'i pätevate võtmete jaoks.
    /// </summary>
    public bool ShowApiKeyFormatWarning
    {
        get
        {
            var key = SettingsApiKeyInput?.Trim() ?? string.Empty;
            if (key.Length == 0) return false;
            // Google Gemini: vana "AIza..." või uus "AQ...."
            if (key.StartsWith("AIza", StringComparison.Ordinal) ||
                key.StartsWith("AQ.", StringComparison.Ordinal)) return false;
            // Teiste teenuste pakkuja äratuntavad vormingud.
            return key.StartsWith("sk-", StringComparison.Ordinal)
                || key.StartsWith("ghp_", StringComparison.Ordinal)
                || key.StartsWith("github_pat_", StringComparison.Ordinal)
                || key.StartsWith("xox", StringComparison.Ordinal);
        }
    }

    public bool IsApiKeyVisible { get => _isApiKeyVisible; set { _isApiKeyVisible = value; OnPropertyChanged(); } }

    /// <summary>Teemavaliku indeks seadistuste dialoogis: 0 = hele, 1 = tume.</summary>
    public int SettingsThemeIndex
    {
        get => _settingsThemeIndex;
        set { _settingsThemeIndex = value; OnPropertyChanged(); }
    }

    public ICommand OpenSettingsCommand => new RelayCommand(OpenSettings);
    public ICommand CloseSettingsCommand => new RelayCommand(() => IsSettingsOpen = false);
    public ICommand SaveSettingsCommand => new RelayCommand(SaveSettings);

    private void OpenSettings()
    {
        SettingsApiKeyInput = _settings.GeminiApiKey;
        SettingsThemeIndex = _settings.DefaultDarkTheme ? 1 : 0;
        IsApiKeyVisible = false;
        IsSettingsOpen = true;
    }

    private void SaveSettings()
    {
        _settings.GeminiApiKey = SettingsApiKeyInput.Trim();
        var dark = SettingsThemeIndex == 1;
        _settings.DefaultDarkTheme = dark;
        _repository.SaveSettings(_settings);
        IsSettingsOpen = false;
        ThemeChanged?.Invoke(dark);
    }

    /// <summary>
    /// Salvestab teema eelistuse andmebaasi. Kasutame seda nii
    /// pealkirja teema nupust kui ka seadistuste dialoogist.
    /// </summary>
    public void SaveThemePreference(bool dark)
    {
        if (_settings.DefaultDarkTheme == dark) return;
        _settings.DefaultDarkTheme = dark;
        _repository.SaveSettings(_settings);
        ThemeChanged?.Invoke(dark);
    }

    /// <summary>
    /// Vanemas versioonis hoiti API võtit failis appsettings.json.
    /// Koomeerime selle andmebaasi, kui failis on reaalne võti ja
    /// andmebaas on tühi.
    /// </summary>
    private void MigrateApiKeyFromConfig()
    {
        if (!string.IsNullOrWhiteSpace(_settings.GeminiApiKey)) return;
        var config = AppSettings.Load();
        if (!config.HasApiKey) return;
        _settings.GeminiApiKey = config.Gemini.ApiKey.Trim();
        _repository.SaveSettings(_settings);
    }

    public ProjectGroup? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            _selectedGroup = value;
            _selectedMember = null;
            // Filtri liige ei pruugi uues rühmas eksisteerida.
            if (value is not null && FilteredMember is not null && !value.Members.Contains(FilteredMember))
            {
                FilteredMember = null;
            }
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedGroup));
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(CurrentGroupTitle));
            OnPropertyChanged(nameof(HasParentTask));
            OnPropertyChanged(nameof(TasksView));
            RefreshTaskFilter();
        }
    }

    public GroupMember? SelectedMember { get => _selectedMember; set { _selectedMember = value; OnPropertyChanged(); } }
    public string NewGroupName { get => _newGroupName; set { _newGroupName = value; OnPropertyChanged(); } }
    public string NewMemberName { get => _newMemberName; set { _newMemberName = value; OnPropertyChanged(); } }
    public string ParentTaskName { get => _parentTaskName; set { _parentTaskName = value; OnPropertyChanged(); } }
    public string ParentTaskDescription { get => _parentTaskDescription; set { _parentTaskDescription = value; OnPropertyChanged(); } }
    public bool IsTaskComposerOpen { get => _isTaskComposerOpen; set { _isTaskComposerOpen = value; OnPropertyChanged(); } }
    public bool IsParentTaskEditOpen { get => _isParentTaskEditOpen; set { _isParentTaskEditOpen = value; OnPropertyChanged(); } }
    public string ParentTaskEditName { get => _parentTaskEditName; set { _parentTaskEditName = value; OnPropertyChanged(); } }
    public string ParentTaskEditDescription { get => _parentTaskEditDescription; set { _parentTaskEditDescription = value; OnPropertyChanged(); } }
    public bool IsDeleteConfirmOpen { get => _isDeleteConfirmOpen; set { _isDeleteConfirmOpen = value; OnPropertyChanged(); } }
    public string DeleteConfirmText { get => _deleteConfirmText; set { _deleteConfirmText = value; OnPropertyChanged(); } }
    public bool IsGenerationOverlayOpen { get => _isGenerationOverlayOpen; set { _isGenerationOverlayOpen = value; OnPropertyChanged(); } }
    public bool IsDistributionNoticeOpen { get => _isDistributionNoticeOpen; set { _isDistributionNoticeOpen = value; OnPropertyChanged(); } }

    /// <summary>
    /// Rühma liige, kelle ülesanded praegu nimekirjas kuvatakse.
    /// Null tähendab, et näidatakse kõiki ülesandeid.
    /// </summary>
    public GroupMember? FilteredMember
    {
        get => _filteredMember;
        set
        {
            _filteredMember = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasFilteredMember));
            RefreshTaskFilter();
        }
    }

    public bool HasFilteredMember => FilteredMember is not null;

    /// <summary>
    /// Valitud rühma ülesannete nimekiri, mis arvestab liigfiltrit.
    /// </summary>
    public ICollectionView? TasksView =>
        SelectedGroup is null ? null : CollectionViewSource.GetDefaultView(SelectedGroup.Tasks);
    public ProjectTask? TaskDetails { get => _taskDetails; set { _taskDetails = value; OnPropertyChanged(); } }
    public bool IsTaskDetailsOpen { get => _isTaskDetailsOpen; set { _isTaskDetailsOpen = value; OnPropertyChanged(); } }
    public bool HasGeneratedTasks => GeneratedTasks.Count > 0;
    public bool IsGenerating { get => _isGenerating; set { _isGenerating = value; OnPropertyChanged(); } }
    public string GenerationStatus { get => _generationStatus; set { _generationStatus = value; OnPropertyChanged(); } }
    public string RegenerationFeedback { get => _regenerationFeedback; set { _regenerationFeedback = value; OnPropertyChanged(); } }
    public bool HasSelectedGroup => SelectedGroup is not null;
    public bool HasParentTask => SelectedGroup?.ParentTask is not null;
    public bool IsEmpty => Groups.Count == 0;
    public string CurrentGroupTitle => SelectedGroup is null ? Strings.SelectGroupHint : SelectedGroup.Name;

    public ICommand AddGroupCommand => new RelayCommand(AddGroup);
    public ICommand DeleteGroupCommand => new RelayCommand(DeleteGroup);
    public ICommand AddMemberCommand => new RelayCommand(AddMember);
    public ICommand DeleteMemberCommand => new RelayCommand(DeleteMember);
    public ICommand OpenTaskComposerCommand => new RelayCommand(() =>
    {
        if (SelectedGroup?.ParentTask is null) IsTaskComposerOpen = true;
        else OpenParentTaskEdit();
    });
    public ICommand CloseTaskComposerCommand => new RelayCommand(() => IsTaskComposerOpen = false);
    public ICommand CreateTemplateCommand => new RelayCommand(CreateTemplate);
    public ICommand DeleteParentTaskCommand => new RelayCommand(DeleteParentTask);
    public ICommand OpenParentTaskEditCommand => new RelayCommand(OpenParentTaskEdit);
    public ICommand CancelParentTaskEditCommand => new RelayCommand(() => IsParentTaskEditOpen = false);
    public ICommand SaveParentTaskEditCommand => new RelayCommand(SaveParentTaskEdit);
    public ICommand CreateTasksFromParentCommand => new RelayCommand(CreateTasksFromParent);
    public ICommand RegenerateTasksCommand => new RelayCommand(RegenerateTasks);
    public ICommand AcceptGeneratedTasksCommand => new RelayCommand(AcceptGeneratedTasks);
    public ICommand CloseGenerationCommand => new RelayCommand(() => IsGenerationOverlayOpen = false);
    public ICommand CloseTaskDetailsCommand => new RelayCommand(() => IsTaskDetailsOpen = false);
    public ICommand CloseDistributionNoticeCommand => new RelayCommand(() => IsDistributionNoticeOpen = false);
    public ICommand ClearMemberFilterCommand => new RelayCommand(() => FilteredMember = null);

    /// <summary>
    /// Avab valitud alamsammu üksikasjade akna (topeltklõps nimekirjas).
    /// </summary>
    public void OpenTaskDetails(ProjectTask task)
    {
        TaskDetails = task;
        IsTaskDetailsOpen = true;
    }
    public ICommand ConfirmDeleteCommand => new RelayCommand(ConfirmDelete);
    public ICommand CancelDeleteCommand => new RelayCommand(CancelDelete);

    private void AddGroup()
    {
        var name = NewGroupName.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        var group = new ProjectGroup { Name = name };
        Groups.Add(group);
        SelectedGroup = group;
        NewGroupName = string.Empty;
        OnPropertyChanged(nameof(IsEmpty));
        Save();
    }

    private void DeleteGroup()
    {
        if (SelectedGroup is null) return;
        var group = SelectedGroup;
        DeleteConfirmText = string.Format(Strings.DeleteGroupConfirm, group.Name);
        _pendingDeleteAction = () =>
        {
            Groups.Remove(group);
            SelectedGroup = Groups.FirstOrDefault();
            OnPropertyChanged(nameof(IsEmpty));
        };
        IsDeleteConfirmOpen = true;
    }

    private void AddMember()
    {
        var name = NewMemberName.Trim();
        if (SelectedGroup is null || string.IsNullOrWhiteSpace(name)) return;
        SelectedGroup.Members.Add(new GroupMember { Name = name });
        NewMemberName = string.Empty;
        DistributeAndNotify(SelectedGroup);
        Save();
    }

    private void DeleteMember()
    {
        if (SelectedGroup is null || SelectedMember is null) return;
        var member = SelectedMember;
        DeleteConfirmText = string.Format(Strings.DeleteMemberConfirm, member.Name);
        _pendingDeleteAction = () =>
        {
            SelectedGroup.Members.Remove(member);
            SelectedMember = null;
            if (FilteredMember?.Id == member.Id) FilteredMember = null;
            // Eemaldatud liikme valminud ülesanded ei saa temale
            // viidata ja jäävad seega omata listiks.
            foreach (var task in SelectedGroup.Tasks.Where(t => t.Status == TaskStatus.Completed && t.AssignedMemberId == member.Id))
            {
                task.AssignedMemberId = null;
            }
            DistributeAndNotify(SelectedGroup);
        };
        IsDeleteConfirmOpen = true;
    }

    private void ConfirmDelete()
    {
        var action = _pendingDeleteAction;
        _pendingDeleteAction = null;
        IsDeleteConfirmOpen = false;
        action?.Invoke();
        Save();
    }

    private void CancelDelete()
    {
        _pendingDeleteAction = null;
        IsDeleteConfirmOpen = false;
    }

    private void CreateTemplate()
    {
        if (SelectedGroup is null || string.IsNullOrWhiteSpace(ParentTaskName)) return;

        SelectedGroup.ParentTask = new ParentTask
        {
            Name = ParentTaskName.Trim(),
            Description = ParentTaskDescription.Trim()
        };
        ParentTaskName = string.Empty;
        ParentTaskDescription = string.Empty;
        IsTaskComposerOpen = false;
        OnPropertyChanged(nameof(HasParentTask));
        Save();
    }

    private void DeleteParentTask()
    {
        if (SelectedGroup?.ParentTask is null) return;
        var parent = SelectedGroup.ParentTask;
        DeleteConfirmText = string.Format(Strings.DeleteParentConfirm, parent.Name);
        _pendingDeleteAction = () =>
        {
            if (SelectedGroup is not null) SelectedGroup.ParentTask = null;
            OnPropertyChanged(nameof(HasParentTask));
        };
        IsDeleteConfirmOpen = true;
    }

    private void OpenParentTaskEdit()
    {
        if (SelectedGroup?.ParentTask is null) return;
        ParentTaskEditName = SelectedGroup.ParentTask.Name;
        ParentTaskEditDescription = SelectedGroup.ParentTask.Description;
        IsParentTaskEditOpen = true;
    }

    /// <summary>
    /// Salvestab redigeeritud ParentTask andmed ilma ülesandeid genereerimata.
    /// </summary>
    private void SaveParentTaskEdit()
    {
        if (SelectedGroup?.ParentTask is null) return;
        if (!string.IsNullOrWhiteSpace(ParentTaskEditName))
        {
            SelectedGroup.ParentTask.Name = ParentTaskEditName.Trim();
            SelectedGroup.ParentTask.Description = ParentTaskEditDescription.Trim();
        }
        Save();
        IsParentTaskEditOpen = false;
    }

    private void CreateTasksFromParent()
    {
        if (SelectedGroup?.ParentTask is null) return;
        SaveParentTaskEdit();
        RegenerationFeedback = string.Empty;
        StartGeneration(null);
    }

    private void RegenerateTasks()
    {
        StartGeneration(RegenerationFeedback);
    }

    private void AcceptGeneratedTasks()
    {
        if (SelectedGroup is null) return;
        foreach (var row in GeneratedTasks.Where(row => row.IsSelected))
        {
            SelectedGroup.Tasks.Add(row.ToProjectTask());
        }
        GeneratedTasks.Clear();
        OnPropertyChanged(nameof(HasGeneratedTasks));
        RegenerationFeedback = string.Empty;
        IsGenerationOverlayOpen = false;
        DistributeAndNotify(SelectedGroup);
        Save();
    }

    private async void StartGeneration(string? feedback)
    {
        if (IsGenerating || SelectedGroup?.ParentTask is null) return;

        if (string.IsNullOrWhiteSpace(_settings.GeminiApiKey))
        {
            GenerationStatus = Strings.ApiKeyMissingStatus;
            IsGenerationOverlayOpen = true;
            return;
        }

        IsGenerating = true;
        GenerationStatus = Strings.GeneratingStatus;
        IsGenerationOverlayOpen = true;
        try
        {
            var prompt = BuildPrompt(SelectedGroup.ParentTask, feedback);
            using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            var service = new TaskGenerationService(httpClient, _settings.GeminiApiKey, _geminiModel);
            var tasks = await service.GenerateAsync(prompt);

            GeneratedTasks.Clear();
            foreach (var task in tasks)
            {
                GeneratedTasks.Add(new GeneratedTaskRowViewModel(task));
            }
            GenerationStatus = string.Empty;
            OnPropertyChanged(nameof(HasGeneratedTasks));
        }
        catch (Exception ex)
        {
            GenerationStatus = ex is GeminiApiException apiEx
                ? apiEx.Message
                : Strings.GenerationFailedStatus;
        }
        finally
        {
            IsGenerating = false;
        }
    }

    private static string BuildPrompt(ParentTask parent, string? feedback)
    {
        var template = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Prompts", "task-generation.txt"));
        var feedbackSection = string.IsNullOrWhiteSpace(feedback)
            ? string.Empty
            : $"The user asked for changes to the previous result: {feedback.Trim()}{Environment.NewLine}Adjust the task list accordingly.";
        return template
            .Replace("{name}", parent.Name)
            .Replace("{description}", parent.Description)
            .Replace("{feedback}", feedbackSection);
    }
}
