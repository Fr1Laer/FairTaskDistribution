using System.Collections.ObjectModel;
using System.Windows.Input;
using FairTask.Core.Models;
using FairTask.WpfApp.Properties;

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
    private bool _isDeleteConfirmOpen;
    private string _deleteConfirmText = string.Empty;
    private Action? _pendingDeleteAction;

    public ObservableCollection<ProjectGroup> Groups { get; } = [];

    public ProjectGroup? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            _selectedGroup = value;
            _selectedMember = null;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedGroup));
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(CurrentGroupTitle));
        }
    }

    public GroupMember? SelectedMember { get => _selectedMember; set { _selectedMember = value; OnPropertyChanged(); } }
    public string NewGroupName { get => _newGroupName; set { _newGroupName = value; OnPropertyChanged(); } }
    public string NewMemberName { get => _newMemberName; set { _newMemberName = value; OnPropertyChanged(); } }
    public string ParentTaskName { get => _parentTaskName; set { _parentTaskName = value; OnPropertyChanged(); } }
    public string ParentTaskDescription { get => _parentTaskDescription; set { _parentTaskDescription = value; OnPropertyChanged(); } }
    public bool IsTaskComposerOpen { get => _isTaskComposerOpen; set { _isTaskComposerOpen = value; OnPropertyChanged(); } }
    public bool IsDeleteConfirmOpen { get => _isDeleteConfirmOpen; set { _isDeleteConfirmOpen = value; OnPropertyChanged(); } }
    public string DeleteConfirmText { get => _deleteConfirmText; set { _deleteConfirmText = value; OnPropertyChanged(); } }
    public bool HasSelectedGroup => SelectedGroup is not null;
    public bool IsEmpty => Groups.Count == 0;
    public string CurrentGroupTitle => SelectedGroup is null ? Strings.SelectGroupHint : SelectedGroup.Name;

    public ICommand AddGroupCommand => new RelayCommand(AddGroup);
    public ICommand DeleteGroupCommand => new RelayCommand(DeleteGroup);
    public ICommand AddMemberCommand => new RelayCommand(AddMember);
    public ICommand DeleteMemberCommand => new RelayCommand(DeleteMember);
    public ICommand OpenTaskComposerCommand => new RelayCommand(() => IsTaskComposerOpen = true);
    public ICommand CloseTaskComposerCommand => new RelayCommand(() => IsTaskComposerOpen = false);
    public ICommand CreateTemplateCommand => new RelayCommand(CreateTemplate);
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
        };
        IsDeleteConfirmOpen = true;
    }

    private void ConfirmDelete()
    {
        var action = _pendingDeleteAction;
        _pendingDeleteAction = null;
        IsDeleteConfirmOpen = false;
        action?.Invoke();
    }

    private void CancelDelete()
    {
        _pendingDeleteAction = null;
        IsDeleteConfirmOpen = false;
    }

    private void CreateTemplate()
    {
        if (SelectedGroup is null || string.IsNullOrWhiteSpace(ParentTaskName)) return;

        IsTaskComposerOpen = false;
    }
}
