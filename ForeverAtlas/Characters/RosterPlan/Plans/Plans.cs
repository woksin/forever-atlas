using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.RosterPlan.Plans;

[ReadModel]
public record CharacterRosterPlan(CharacterId Id, WorkspaceId WorkspaceId, RosterPlan Plan)
{
    public static CharacterRosterPlan Reduce(RosterPlanSet set, CharacterRosterPlan? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), set.WorkspaceId, set.Plan);

    public static CharacterRosterPlan Reduce(RosterPlanRestored restored, CharacterRosterPlan? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), restored.WorkspaceId, restored.Plan);

    public static CharacterRosterPlan? Reduce(WorkspaceItemRemoved removed, CharacterRosterPlan? current) => null;
    public static CharacterRosterPlan? Reduce(CharacterRemovedWithWorkspace removed, CharacterRosterPlan? current) => null;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("roster-plan-restored")]
public record RosterPlanRestored(WorkspaceId WorkspaceId, RosterPlan Plan);
