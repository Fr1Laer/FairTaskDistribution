using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Windows.Data;
using System.Windows.Input;
using FairTask.Core.Data;
using FairTask.Core.Models;
using FairTask.Core.Services;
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
    private bool _isRedistributeConfirmOpen;
    private Action? _pendingDeleteAction;
    /// <summary>Tegevus, mida kinnitushüpikaku "Ei"-nupp täidab, kui
    /// küsimus ei ole puhtalt kustutamine (nt mustandite jätmine vs
    /// kustutamine). Null tähendab tavapärast tühistamist.</summary>
    private Action? _pendingCancelAction;
    private bool _isGenerationOverlayOpen;
    private ProjectTask? _taskDetails;
    private bool _isTaskDetailsOpen;
    private bool _isNewTaskMode;
    private string _taskEditName = string.Empty;
    private string _taskEditDescription = string.Empty;
    private TaskDifficulty _taskEditDifficulty = TaskDifficulty.Medium;
    private string _taskEditHoursText = "1";
    private bool _isGenerating;
    private string _generationStatus = string.Empty;
    private string _regenerationFeedback = string.Empty;
    private bool _isDistributionNoticeOpen;
    private GroupMember? _filteredMember;
    private readonly UserSettings _settings;
    private string _settingsApiKeyInput = string.Empty;
    private bool _isApiKeyVisible;
    private bool _isSettingsOpen;
    private int _settingsThemeIndex;

    public ObservableCollection<ProjectGroup> Groups { get; } = [];

    /// <summary>
    /// Generatsiooni akna read: valitud rühma heakskiitmata mustandid.
    /// Kuna mustandid on salvestatud andmebaasis, taastatakse nimekiri
    /// ka pärast rakenduse taaskäivitamist.
    /// </summary>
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
    /// Jaotab ainult uued (veel määramata) ülesanded, jättes varasemad
    /// määramised puutmatuks. Kasutame seda peale genereeritud
    /// ülesannete heakskiitmist, et olemasolev jaotus ei muutuks.
    /// </summary>
    private void DistributeNewAndNotify(ProjectGroup? group)
    {
        if (group is null) return;
        var result = TaskDistributor.DistributeNew(group);
        if (result.UnassignedCount > 0) IsDistributionNoticeOpen = true;
        RefreshTaskFilter();
    }

    /// <summary>
    /// Rakendab liigfiltrí praeguse rühma ülesannete nimekiri vaatele.
    /// Ka mustandid (IsDraft) kuvatakse nimekirjas tavaliste
    /// ülesannetena — neid saab siin redigeerida, kuid jaotamine
    /// jätab need kuni heakskiidini vahele.
    /// </summary>
    private void RefreshTaskFilter()
    {
        if (SelectedGroup is null) return;
        var view = CollectionViewSource.GetDefaultView(SelectedGroup.Tasks);
        var filter = FilteredMember;
        view.Filter = obj => obj is ProjectTask task
            && (filter is null || task.AssignedMemberId == filter.Id);
        RefreshMemberWorkloads();
    }

    /// <summary>
    /// Valueb kõigi liikmete koormusnäidajad (tunnid ja skoor)
    /// mittevalminud ülesannete põhjal, täpselt nagu jaotusalgorithmki:
    /// mustandid ja valminud ülesanded ei loe. Seda kutsutakse pärast
    /// igat jaotust või ülesande muudatust, et näitaja oleks kohe õige.
    /// </summary>
    private void RefreshMemberWorkloads()
    {
        if (SelectedGroup is null) return;
        var pending = SelectedGroup.Tasks
            .Where(t => !t.IsDraft && t.Status != TaskStatus.Completed)
            .ToList();
        foreach (var member in SelectedGroup.Members)
        {
            var memberTasks = pending.Where(t => t.AssignedMemberId == member.Id).ToList();
            member.WorkloadHours = memberTasks.Sum(t => t.EstimatedHours);
            member.WorkloadScore = TaskScoring.GetTotalScore(memberTasks);
        }
    }

    /// <summary>
    /// Jaotab kõik mittevalminud ülesanded algusest peale ümber,
    /// asendades ka varasemad (ka käsitsi) määramised. Kuna tegu on
    /// ohtliku tegevusega, küsitakse enne kasutajalt kinnitust.
    /// </summary>
    private void RequestRedistribute()
    {
        if (SelectedGroup is null) return;
        IsRedistributeConfirmOpen = true;
    }

    private void ConfirmRedistribute()
    {
        IsRedistributeConfirmOpen = false;
        if (SelectedGroup is null) return;
        var result = TaskDistributor.Distribute(SelectedGroup);
        if (result.UnassignedCount > 0) IsDistributionNoticeOpen = true;
        RefreshTaskFilter();
        Save();
    }

    private void CancelRedistribute() => IsRedistributeConfirmOpen = false;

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
        // Mustandeid ei jaotata ega kuvata staatumust, kuni kasutaja
        // need heaks kiidab; seega ei saa staadiumit vahetada.
        if (task.IsDraft) return;
        task.Status = task.Status switch
        {
            TaskStatus.NotStarted => TaskStatus.InProgress,
            TaskStatus.InProgress => TaskStatus.Completed,
            _ => TaskStatus.NotStarted
        };
        Save();
        // Kui ülesanne väljub Complete-st ja on endiselt määramata (nt
        // täitja kustutati rühmast), jaotame selle kohe valikuliselt,
        // et "Määramata" oleks vaid lühiaegne seisund.
        if (task.Status != TaskStatus.Completed && task.AssignedMemberId is null && !task.IsDraft)
        {
            DistributeNewAndNotify(SelectedGroup);
            Save();
        }
        // Staadium muudab mittevalminud ülesannete hulka, seega
        // värskendame ka liikmete koormusnäidajaid.
        RefreshMemberWorkloads();
    }

    /// <summary>
    /// Teema eelistus, mis rakendatakse rakenduse käivitamisel.
    /// </summary>
    public bool DefaultDarkTheme => _settings.DefaultDarkTheme;

    /// <summary>
    /// Praegune Gemini mudel. Mudel on koodis konstandina fikseeritud,
    /// seega kuvame selle seadiste aknas ainult teabeks.
    /// </summary>
    public string UsedGeminiModel => TaskGenerationService.DefaultModel;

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
            RefreshGeneratedTasks();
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
    public bool IsRedistributeConfirmOpen { get => _isRedistributeConfirmOpen; set { _isRedistributeConfirmOpen = value; OnPropertyChanged(); } }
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
    public ICommand OpenNewTaskCommand => new RelayCommand(OpenNewTask);
    public ICommand SaveTaskDetailsCommand => new RelayCommand(SaveTaskDetails);
    public ICommand DeleteCurrentTaskCommand => new RelayCommand(DeleteCurrentTask);
    public ICommand AcceptCurrentTaskCommand => new RelayCommand(AcceptCurrentTask);
    public ICommand CloseDistributionNoticeCommand => new RelayCommand(() => IsDistributionNoticeOpen = false);
    public ICommand RedistributeAllCommand => new RelayCommand(RequestRedistribute);
    public ICommand ConfirmRedistributeCommand => new RelayCommand(ConfirmRedistribute);
    public ICommand CancelRedistributeCommand => new RelayCommand(CancelRedistribute);
    public ICommand ClearMemberFilterCommand => new RelayCommand(() => FilteredMember = null);

    /// <summary>
    /// Taastab generatsiooni akna read valitud rühma mustanditest.
    /// Kuna mustandid elavad andmebaasis, töötab see ka pärast
    /// rakenduse taaskäivitamist.
    /// </summary>
    private void RefreshGeneratedTasks()
    {
        GeneratedTasks.Clear();
        if (SelectedGroup is not null)
        {
            foreach (var task in SelectedGroup.Tasks.Where(t => t.IsDraft).ToList())
            {
                GeneratedTasks.Add(new GeneratedTaskRowViewModel(task, Save, () => DeleteGeneratedTask(task)));
            }
        }
        OnPropertyChanged(nameof(HasGeneratedTasks));
    }

    /// <summary>
    /// Eemaldab mustandigeneratsiooni aknast. Mustand kaob täielikult,
    /// sest ta veel eksisteerib ainult generaatori pakkumise kujul.
    /// </summary>
    private void DeleteGeneratedTask(ProjectTask task)
    {
        if (SelectedGroup is null || !task.IsDraft) return;
        SelectedGroup.Tasks.Remove(task);
        RefreshGeneratedTasks();
        Save();
    }

    /// <summary>
    /// Avab ülesande üksikasjade akna redigeerimisvalmis (topeltklõps
    /// nimekirjas). Väljad laetakse hetkeseisust, salvestamine toimub
    /// "Salvesta" nupuga; "Tühista" ei muuda midagi.
    /// </summary>
    public void OpenTaskDetails(ProjectTask task)
    {
        TaskDetails = task;
        _isNewTaskMode = false;
        OnPropertyChanged(nameof(IsNewTaskMode));
        _taskEditName = task.Name;
        _taskEditDescription = task.Description;
        _taskEditDifficulty = task.Difficulty ?? TaskDifficulty.Medium;
        _taskEditHoursText = task.EstimatedHours.ToString();
        OnPropertyChanged(nameof(TaskEditName));
        OnPropertyChanged(nameof(TaskEditDescription));
        OnPropertyChanged(nameof(TaskEditDifficulty));
        OnPropertyChanged(nameof(TaskEditHoursText));
        OnPropertyChanged(nameof(IsDraftDetails));
        OnPropertyChanged(nameof(IsTaskMetaVisible));
        IsTaskDetailsOpen = true;
    }

    /// <summary>
    /// Avab sama akna uue, käsisisestatava ülesande jaoks. Ülesanne
    /// lisatakse rühma ja jagatakse liikmete vahel samale loogikale
    /// (LPT) nagu genereeritud ülesandedki.
    /// </summary>
    public void OpenNewTask()
    {
        if (SelectedGroup is null) return;
        TaskDetails = null;
        _isNewTaskMode = true;
        OnPropertyChanged(nameof(IsNewTaskMode));
        _taskEditName = string.Empty;
        _taskEditDescription = string.Empty;
        _taskEditDifficulty = TaskDifficulty.Medium;
        _taskEditHoursText = "1";
        OnPropertyChanged(nameof(TaskEditName));
        OnPropertyChanged(nameof(TaskEditDescription));
        OnPropertyChanged(nameof(TaskEditDifficulty));
        OnPropertyChanged(nameof(TaskEditHoursText));
        OnPropertyChanged(nameof(IsDraftDetails));
        OnPropertyChanged(nameof(IsTaskMetaVisible));
        IsTaskDetailsOpen = true;
    }

    public bool IsNewTaskMode => _isNewTaskMode;

    /// <summary>
    /// True, kui üksikasjade aknas on avatud mustand. Sellisel juhul
    /// kuvame aknas "Kinnita" nupu (asendades "Salvesta"), mis muudab
    /// mustandi päris ülesandeks ja jaotab selle.
    /// </summary>
    public bool IsDraftDetails => TaskDetails is { IsDraft: true };

    /// <summary>
    /// Staatus- ja täitjareana on nähtav ainult olemasoleva, kinnitatud
    /// ülesande korral: uusi ülesandeid veel ei eksisteeri ja mustandeid
    /// ei kuvata staatumust ega täitjat, kuni need kinnitatakse.
    /// </summary>
    public bool IsTaskMetaVisible => !_isNewTaskMode && TaskDetails is not null && !TaskDetails.IsDraft;

    /// <summary>
    /// Kiidab üksikasjade aknas avatud mustandi heaks: rakendab enne
    /// väljade muudatused, muudab mustandi päris ülesandeks ja jaotab
    /// alles määramata ülesanded (variant A).
    /// </summary>
    private void AcceptCurrentTask()
    {
        if (SelectedGroup is null || TaskDetails is not { IsDraft: true } task) return;
        var name = TaskEditName.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        var hours = int.TryParse(TaskEditHoursText.Trim(), out var parsed) && parsed > 0 ? parsed : 1;

        task.Name = name;
        task.Description = TaskEditDescription.Trim();
        task.Difficulty = TaskEditDifficulty;
        task.EstimatedHours = hours;
        task.IsDraft = false;
        OnPropertyChanged(nameof(IsDraftDetails));
        OnPropertyChanged(nameof(IsTaskMetaVisible));
        Save();
        DistributeNewAndNotify(SelectedGroup);
        RefreshGeneratedTasks();
        IsTaskDetailsOpen = false;
    }
    public string TaskEditName { get => _taskEditName; set { _taskEditName = value; OnPropertyChanged(); } }
    public string TaskEditDescription { get => _taskEditDescription; set { _taskEditDescription = value; OnPropertyChanged(); } }
    public TaskDifficulty TaskEditDifficulty { get => _taskEditDifficulty; set { _taskEditDifficulty = value; OnPropertyChanged(); } }
    public string TaskEditHoursText { get => _taskEditHoursText; set { _taskEditHoursText = value; OnPropertyChanged(); } }

    /// <summary>
    /// Salvestab üksikasjade akna sisu. Uue ülesande korral lisame ta
    /// rühma ja jagame alles määramata jäänud ülesanded edasi;
    /// olemasoleva ülesande korral ei puuduta olemasolevaid
    /// määramisi (variant A), kuid veel määramata ülesanded
    /// jagatakse kohe.
    /// </summary>
    private void SaveTaskDetails()
    {
        if (SelectedGroup is null) return;
        var name = TaskEditName.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        var hours = int.TryParse(TaskEditHoursText.Trim(), out var parsed) && parsed > 0 ? parsed : 1;

        if (_isNewTaskMode)
        {
            SelectedGroup.Tasks.Add(new ProjectTask
            {
                Name = name,
                Description = TaskEditDescription.Trim(),
                Difficulty = TaskEditDifficulty,
                EstimatedHours = hours
            });
            DistributeNewAndNotify(SelectedGroup);
            Save();
        }
        else if (TaskDetails is { } task)
        {
            task.Name = name;
            task.Description = TaskEditDescription.Trim();
            task.Difficulty = TaskEditDifficulty;
            task.EstimatedHours = hours;
            Save();
            // Variant A: veel määramata ülesanded jagame ära;
            // olemasolevaid määramisi ei puuduta.
            if (task.AssignedMemberId is null && !task.IsDraft)
            {
                DistributeNewAndNotify(SelectedGroup);
            }
            else
            {
                RefreshTaskFilter();
            }
        }
        IsTaskDetailsOpen = false;
    }

    /// <summary>
    /// Kustutab redigeeritava ülesande kinnitushüpikakna kaudu.
    /// </summary>
    private void DeleteCurrentTask()
    {
        if (_isNewTaskMode || TaskDetails is null || SelectedGroup is null) return;
        var task = TaskDetails;
        DeleteConfirmText = string.Format(Strings.DeleteTaskConfirm, task.Name);
        _pendingDeleteAction = () =>
        {
            SelectedGroup.Tasks.Remove(task);
            RefreshMemberWorkloads();
            RefreshGeneratedTasks();
            Save();
        };
        // Kinnitushüpikaken kuvatakse pärast üksikasjade akna sulgemist,
        // et kaks alakesta ei kattuks.
        IsTaskDetailsOpen = false;
        IsDeleteConfirmOpen = true;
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
        _pendingCancelAction = null;
        IsDeleteConfirmOpen = false;
        action?.Invoke();
        Save();
    }

    private void CancelDelete()
    {
        // "Ei"-nupp ei pruugi tähendada lihtsalt tühistamist: kui on
        // seatud varutegevus (nt mustandite jätmine), täidame selle.
        var action = _pendingCancelAction;
        _pendingDeleteAction = null;
        _pendingCancelAction = null;
        IsDeleteConfirmOpen = false;
        if (action is not null)
        {
            action.Invoke();
            Save();
        }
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
            if (SelectedGroup is not null)
            {
                SelectedGroup.ParentTask = null;
                // Kuna mustandid on seotud peamise ülesande genereerimisega,
                // kaotame ka veel heakskiitmata mustandid.
                foreach (var draft in SelectedGroup.Tasks.Where(t => t.IsDraft).ToList())
                {
                    SelectedGroup.Tasks.Remove(draft);
                }
            }
            OnPropertyChanged(nameof(HasParentTask));
            RefreshGeneratedTasks();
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
        var unselected = GeneratedTasks.Where(row => !row.IsSelected)
            .Select(row => row.Task).ToList();

        if (unselected.Count > 0)
        {
            // Äravalimata mustandid ei tohi "kaugele elu minna": küsime,
            // kas need kustutada või nimekirja jätta. Jäetud mustandeid
            // saab hiljem üksikasjade aknas heaks kiita või kustutada.
            DeleteConfirmText = string.Format(Strings.UnselectedDraftsQuestion, unselected.Count);
            _pendingDeleteAction = () =>
            {
                foreach (var draft in unselected)
                {
                    SelectedGroup.Tasks.Remove(draft);
                }
                FinalizeAcceptance();
            };
            _pendingCancelAction = FinalizeAcceptance;
            IsGenerationOverlayOpen = false;
            IsDeleteConfirmOpen = true;
            return;
        }

        FinalizeAcceptance();
    }

    /// <summary>
    /// Teostab valitud mustandite heakskiitmise ja valikujaotuse.
    /// Kutsutakse kas otse või kinnitushüpikaku mõlema nupu tegevusest.
    /// </summary>
    private void FinalizeAcceptance()
    {
        if (SelectedGroup is null) return;
        foreach (var row in GeneratedTasks.Where(row => row.IsSelected).ToList())
        {
            row.Task.Name = row.Task.Name.Trim();
            row.Task.Description = row.Task.Description.Trim();
            // Heakskiit muudab mustandi päris ülesandeks.
            row.Task.IsDraft = false;
        }
        RegenerationFeedback = string.Empty;
        IsGenerationOverlayOpen = false;
        // Variant A: jaotame ainult uued ülesanded, varasemaid
        // määramisi mitte puudutades.
        DistributeNewAndNotify(SelectedGroup);
        Save();
        RefreshGeneratedTasks();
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
            var service = new TaskGenerationService(httpClient, _settings.GeminiApiKey, TaskGenerationService.DefaultModel);
            var tasks = await service.GenerateAsync(prompt);

            // Asendame varasemad mustandid uutega. Varem heaks kiidetud
            // ülesandeid (IsDraft = false) see ei puuduta.
            foreach (var old in SelectedGroup.Tasks.Where(t => t.IsDraft).ToList())
            {
                SelectedGroup.Tasks.Remove(old);
            }
            foreach (var task in tasks)
            {
                SelectedGroup.Tasks.Add(new ProjectTask
                {
                    Name = task.Name.Trim(),
                    Description = task.Description.Trim(),
                    Difficulty = task.Difficulty,
                    EstimatedHours = task.EstimatedHours > 0 ? task.EstimatedHours : 1,
                    IsDraft = true
                });
            }
            Save();
            RefreshGeneratedTasks();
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

    /// <summary>
    /// Laeb prompti malli sisse ehitatud ressurssina. Varem loeti see
    /// failist kaustast Prompts; ressurssina see töötab ka siis, kui
    /// rakendus on levitatud ühe portable exe-failina.
    /// </summary>
    private static string LoadPromptTemplate()
    {
        using var stream = typeof(MainViewModel).Assembly
            .GetManifestResourceStream("FairTask.WpfApp.Prompts.task-generation.txt")
            ?? throw new InvalidOperationException("Prompt template resource is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string BuildPrompt(ParentTask parent, string? feedback)
    {
        var template = LoadPromptTemplate();
        var feedbackSection = string.IsNullOrWhiteSpace(feedback)
            ? string.Empty
            : $"The user asked for changes to the previous result: {feedback.Trim()}{Environment.NewLine}Adjust the task list accordingly.";
        return template
            .Replace("{name}", parent.Name)
            .Replace("{description}", parent.Description)
            .Replace("{feedback}", feedbackSection);
    }
}
