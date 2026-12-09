using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.BuildRetirement;
using ForeverAtlas.Progression.Gear.BuildSelection;
using ForeverAtlas.Progression.Gear.GoalClosing;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.Plan;

/// <summary>
/// The gear decisions of one character: a build per role and the upgrade goals, including closed ones so a plan stays auditable.
/// </summary>
[ReadModel]
public partial record CharacterGearPlan(CharacterId Id, IEnumerable<TargetBuild> Builds, IEnumerable<GearGoal> Goals)
{
    public static CharacterGearPlan? Reduce(WorkspaceItemRemoved removed, CharacterGearPlan? current) => null;
    public static CharacterGearPlan? Reduce(CharacterRemovedWithWorkspace removed, CharacterGearPlan? current) => null;

    public static ISubject<IEnumerable<CharacterGearPlan>> GearPlanForCharacter(CharacterId characterId, IReadModels rm) =>
        rm.Observe<CharacterGearPlan>(plan => plan.Id == characterId);

    public static CharacterGearPlan Reduce(TargetBuildSelected selected, CharacterGearPlan? current, EventContext context)
    {
        current ??= Empty(context);
        var build = new TargetBuild(selected.Role, selected.ContentGoal, selected.Stage, selected.WeightSetKey, selected.WeightSetVersion,
            selected.GameBuild, selected.CatalogVersion, true, false, context.Occurred);
        return current with
        {
            Builds = [.. current.Builds.Where(existing => existing.Role != selected.Role).Select(existing => existing with { Active = false }), build]
        };
    }

    public static CharacterGearPlan Reduce(TargetBuildRetired retired, CharacterGearPlan? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Builds = [.. current.Builds.Select(build => build.Role == retired.Role ? build with { Active = false, Retired = true } : build)]
        };
    }

    public static CharacterGearPlan Reduce(GearUpgradeGoalSet set, CharacterGearPlan? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Goals =
            [
                .. current.Goals.Select(goal => goal.Open && goal.Slot == set.Slot
                    ? goal with { Open = false, ClosedReason = GearGoalCloseReason.Superseded, ClosedAt = context.Occurred }
                    : goal),
                new GearGoal(set.Slot, set.Item, set.PathKey, context.Occurred, true)
            ]
        };
    }

    public static CharacterGearPlan Reduce(GearUpgradeGoalClosed closed, CharacterGearPlan? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Goals = [.. current.Goals.Select(goal => goal.Open && goal.Slot == closed.Slot
                ? goal with { Open = false, ClosedReason = closed.Reason, ClosedAt = context.Occurred }
                : goal)]
        };
    }

    static CharacterGearPlan Empty(EventContext context) => new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), [], []);
}

public record TargetBuild(
    GearRole Role,
    ContentKey? ContentGoal,
    string Stage,
    string WeightSetKey,
    int WeightSetVersion,
    GameBuild GameBuild,
    string CatalogVersion,
    bool Active,
    bool Retired,
    DateTimeOffset SelectedAt);

public record GearGoal(
    int Slot,
    ItemKey Item,
    string? PathKey,
    DateTimeOffset SetAt,
    bool Open,
    GearGoalCloseReason? ClosedReason = null,
    DateTimeOffset? ClosedAt = null);
