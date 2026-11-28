using System.Collections.ObjectModel;

namespace FairTask.Core.Models;

public class ProjectGroup
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public ObservableCollection<GroupMember> Members { get; } = [];
    public ObservableCollection<ProjectTask> Tasks { get; } = [];
}
