// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.RenamingBuild;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record TalentPlanChange(TalentBuildId? BuildId, TalentBuild? Before, TalentBuild? After, TalentBuildId? PriorTarget, TalentBuildId? NextTarget);

internal partial record StreamChanges
{
    internal static StreamChanges? Reduce(TalentBuildSaved saved, StreamChanges? current, EventContext context) =>
        TalentPlanChanged(current, context, saved.Build.Id, CharacterTalentPlans.Reduce(saved, current?.TalentPlans, context));

    internal static StreamChanges? Reduce(TalentBuildRenamed renamed, StreamChanges? current, EventContext context) =>
        TalentPlanChanged(current, context, renamed.BuildId, CharacterTalentPlans.Reduce(renamed, current?.TalentPlans));

    internal static StreamChanges? Reduce(TalentBuildDeleted deleted, StreamChanges? current, EventContext context) =>
        TalentPlanChanged(current, context, deleted.BuildId, CharacterTalentPlans.Reduce(deleted, current?.TalentPlans));

    internal static StreamChanges? Reduce(TalentBuildTargetSet set, StreamChanges? current, EventContext context) =>
        TalentPlanChanged(current, context, null, CharacterTalentPlans.Reduce(set, current?.TalentPlans));

    internal static StreamChanges? Reduce(TalentPlanChangeRestored restored, StreamChanges? current, EventContext context) =>
        TalentPlanChanged(current, context, restored.BuildId, CharacterTalentPlans.Reduce(restored, current?.TalentPlans, context));

    static StreamChanges? TalentPlanChanged(StreamChanges? current, EventContext context, TalentBuildId? id, CharacterTalentPlans? plans)
    {
        if (plans is null) return current;
        var priorPlans = current?.TalentPlans;
        var before = priorPlans?.Find(id);
        var after = plans.Find(id);
        if (TalentBuild.Same(before, after) && priorPlans?.TargetBuildId == plans.TargetBuildId) return current;

        var state = Start(current, context, plans.WorkspaceId) with { TalentPlans = plans };
        var label = after ?? before ?? plans.Find(plans.TargetBuildId) ?? priorPlans?.Find(priorPlans.TargetBuildId);
        // Target and build changes share a part: deleting or undoing them can restore both the build and the target.
        return state.Record(context, RecentChangeKind.TalentPlanChanged, "talent-plans", state.State,
            label?.Name.Value, state.Character(), null, talentPlan: new(id, before, after, priorPlans?.TargetBuildId, plans.TargetBuildId));
    }
}
