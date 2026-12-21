using FairTask.Core.Models;

namespace FairTask.Core.Services;

public static class TaskScoring
{
    public static int GetDifficultyWeight(TaskDifficulty difficulty) => difficulty switch
    {
        TaskDifficulty.Easy => 3,
        TaskDifficulty.Medium => 6,
        TaskDifficulty.Hard => 8,
        _ => 0
    };

    public static int GetTaskScore(int estimatedHours, TaskDifficulty difficulty) =>
        estimatedHours * GetDifficultyWeight(difficulty);

    public static int GetTaskScore(ProjectTask task) =>
        GetTaskScore(task.EstimatedHours, task.Difficulty ?? TaskDifficulty.Easy);

    public static int GetTotalScore(IEnumerable<ProjectTask> tasks) =>
        tasks.Sum(GetTaskScore);
}