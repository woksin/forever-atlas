using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Gear.GearSets;

/// <summary>
/// The gear sets imported for one character. An import replaces the sets from the same addon and leaves the other addon's sets alone.
/// </summary>
[ReadModel]
public record CharacterGearSets(CharacterId Id, WorkspaceId WorkspaceId, IEnumerable<GearSet> Sets)
{
    public static CharacterGearSets? Reduce(WorkspaceItemRemoved removed, CharacterGearSets? current) => null;
    public static CharacterGearSets? Reduce(CharacterRemovedWithWorkspace removed, CharacterGearSets? current) => null;

    public static CharacterGearSets Reduce(GearSetsObserved observed, CharacterGearSets? current, EventContext context)
    {
        var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
        var kept = (current?.Sets ?? []).Where(set => set.Source != observed.Source);
        var added = observed.Sets.Select(set => new GearSet(set.Name, observed.Source, observed.ObservedAt, context.Occurred, set.Slots));
        return new(id, observed.WorkspaceId, [.. kept, .. added]);
    }
}
