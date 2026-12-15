using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Removing;
using ForeverAtlas.Characters.PlannedAlts.Revising;
using ForeverAtlas.Characters.PlannedAlts.Unlinking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.PlannedAlts.Shelf;

public record PlannedAltEntry(PlannedAltId Id, PlannedAltIntent Intent, CharacterId? CharacterId = null);

// One protected decision source per workspace, so two plans cannot claim the same character concurrently.
[ReadModel]
public record PlannedAltBook(WorkspaceId Id, PlannedAltEntry[] Entries)
{
    internal PlannedAltEntry? Find(PlannedAltId? id) => Entries.FirstOrDefault(plan => plan.Id == id);

    public static PlannedAltBook Reduce(AltPlanned planned, PlannedAltBook? current) =>
        new(planned.WorkspaceId, [.. current?.Entries ?? [], new(planned.PlanId, planned.Intent)]);

    public static PlannedAltBook? Reduce(PlannedAltRevised revised, PlannedAltBook? current) =>
        current?.Change(revised.PlanId, plan => plan with { Intent = revised.Intent });

    public static PlannedAltBook? Reduce(PlannedAltRemoved removed, PlannedAltBook? current) =>
        current is null ? null : current with { Entries = [.. current.Entries.Where(plan => plan.Id != removed.PlanId)] };

    public static PlannedAltBook? Reduce(PlannedAltLinkedToCharacter linked, PlannedAltBook? current) =>
        current?.Change(linked.PlanId, plan => plan with { CharacterId = linked.CharacterId });

    public static PlannedAltBook? Reduce(PlannedAltUnlinked unlinked, PlannedAltBook? current) =>
        current?.Change(unlinked.PlanId, plan => plan with { CharacterId = null });

    public static PlannedAltBook? Reduce(WorkspaceDeleted deleted, PlannedAltBook? current) => null;

    PlannedAltBook Change(PlannedAltId id, Func<PlannedAltEntry, PlannedAltEntry> change) =>
        this with { Entries = [.. Entries.Select(plan => plan.Id == id ? change(plan) : plan)] };
}
