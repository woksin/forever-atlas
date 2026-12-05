using System.Reactive.Linq;
using ForeverAtlas.Progression.RaidPrep.Readiness;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.RaidPrep.Summary;

/// <summary>One linked raid plan's checklist progress, not a claim that the raid itself is ready.</summary>
[ReadModel]
public record RaidPrepSummary(WorkspaceId WorkspaceId, RaidPlanId RaidPlanId, DateTimeOffset PlannedAt, int ReadyCount, int TotalCount)
{
    public static ISubject<IEnumerable<RaidPrepSummary>> LinkedRaidPrepInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        RaidPrepObservations.Books(workspaceId, models)
            .Select(book => ObserveLinked(book, workspaceId, models, clock))
            .Switch()
            .AsLiveQuery();

    static IObservable<IEnumerable<RaidPrepSummary>> ObserveLinked(RaidPrepBook? book, WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        var linked = book?.Assignments.Where(assignment => assignment.RaidPlanId is not null).ToArray() ?? [];
        return linked.Length == 0 ? Observable.Return<IEnumerable<RaidPrepSummary>>([]) : Observable.CombineLatest(
            RaidPrepObservations.Observe(linked, workspaceId, models, clock),
            models.Observe<RaidPlan>(plan => plan.WorkspaceId == workspaceId && !plan.Cancelled),
            (checklists, raids) => Summarize(checklists, raids));
    }

    static IEnumerable<RaidPrepSummary> Summarize(IEnumerable<RaidPrepChecklist> checklists, IEnumerable<RaidPlan> raids)
    {
        var byPlan = checklists.ToLookup(checklist => checklist.Assignment.RaidPlanId);
        return [.. raids.Where(plan => byPlan.Contains(plan.Id)).Select(plan => new RaidPrepSummary(plan.WorkspaceId, plan.Id, plan.PlannedAt,
            byPlan[plan.Id].Sum(checklist => checklist.ReadyCount), byPlan[plan.Id].Sum(checklist => checklist.TotalCount)))];
    }
}
