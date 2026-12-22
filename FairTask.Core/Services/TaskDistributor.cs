using FairTask.Core.Models;
using TaskStatus = FairTask.Core.Models.TaskStatus;

namespace FairTask.Core.Services;

/// <summary>
/// Jaotab valmimata ülesanded (alustamata ja pooleli) rühma liikmete
/// vahel ühtlaselt. Valminud ülesanded jäetakse puutmatuks.
/// Ülesanded sorteeritakse skoori järgi kahanevalt ja iga ülesanne
/// antakse väikseima praeguse koormusega liikmele (LPT meetod), mis
/// tagab koormuse võimalikult võrdse jaotuse.
/// </summary>
public static class TaskDistributor
{
    public sealed record Result(int AssignedCount, int UnassignedCount);

    public static Result Distribute(ProjectGroup group)
    {
        var pending = group.Tasks.Where(t => t.Status != TaskStatus.Completed).ToList();
        if (pending.Count == 0) return new Result(0, 0);

        if (group.Members.Count == 0)
        {
            foreach (var task in pending) task.AssignedMemberId = null;
            return new Result(0, pending.Count);
        }

        // Iga liikme praegune koormus algab nullist: jaotame kõik
        // valmimata ülesanded algusest peale, varem jagatuid ei arvestata.
        var loads = group.Members.ToDictionary(m => m.Id, _ => 0);

        // Kahanev sort on stabiilne — sama skooriga ülesanded säilitavad
        // algse järjestuse, jaotus on seega deterministlik.
        var ordered = pending.OrderByDescending(t => TaskScoring.GetTaskScore(t)).ToList();

        var assigned = 0;
        foreach (var task in ordered)
        {
            // MinBy tagastab esimese miinimumi — võrdse koormuse korral
            // saab ülesande see liige, kes lisati rühma varasemalt.
            // Liikmete arv on kontrollitud eespool, seega siht alati olemas.
            var target = group.Members.MinBy(m => loads[m.Id])!;
            task.AssignedMemberId = target.Id;
            loads[target.Id] += TaskScoring.GetTaskScore(task);
            assigned++;
        }

        return new Result(assigned, 0);
    }
}