namespace FairTask.Core.Models;

public class ProjectTask
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TaskDifficulty? Difficulty { get; set; }
    public int EstimatedHours { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.NotStarted;

    /// <summary>
    /// Liige, kellele ülesanne on antud. Null tähendab, et ülesanne
    /// ei ole jagatud (näiteks kui rühmas ei ole liikmeid).
    /// </summary>
    public Guid? AssignedMemberId { get; set; }
}
