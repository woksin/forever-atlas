// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Characters.RosterPlan;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;

namespace ForeverAtlas.Workspaces.Changes.Journal;

internal partial record StreamChanges
{
    internal static StreamChanges? Reduce(RosterPlanSet set, StreamChanges? current, EventContext context) =>
        RosterPlanChanged(current, context, set.WorkspaceId, set.Plan);

    internal static StreamChanges? Reduce(RosterPlanRestored restored, StreamChanges? current, EventContext context) =>
        RosterPlanChanged(current, context, restored.WorkspaceId, restored.Plan);

    static StreamChanges? RosterPlanChanged(StreamChanges? current, EventContext context, WorkspaceId workspaceId, RosterPlan plan)
    {
        if (plan.SameAs(current?.State.AltPlan)) return current;
        var state = Start(current, context, workspaceId);
        return state.Record(context, plan.IsEmpty ? RecentChangeKind.RosterPlanCleared : RecentChangeKind.RosterPlanSet,
            "roster-plan", state.State with { AltPlan = plan }, null, state.Character(), null);
    }
}
