namespace FairTask.Core.Models;

public class GroupMember
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
}
