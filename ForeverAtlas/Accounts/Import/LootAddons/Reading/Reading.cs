using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.LootAddons.Reading;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-loot-addon-evidence-recorded")]
public sealed record CharacterLootAddonEvidenceRecorded(WorkspaceId WorkspaceId, LootAddonEntry[] Entries);

/// <summary>Historical evidence on the character stream, independent of holdings and manual reserve intent.</summary>
[ReadModel]
public sealed record CharacterLootAddonHistory(CharacterId Id, WorkspaceId WorkspaceId, LootAddonEntry[] Entries)
{
    internal const int MaxAwards = 250;
    internal const int MaxReserves = 100;
    internal const int MaxEntries = MaxAwards + MaxReserves;

    public static ISubject<IEnumerable<CharacterLootAddonHistory>> LootAddonHistoryForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<CharacterLootAddonHistory>(row => row.WorkspaceId == workspaceId && row.Id == characterId);

    public static CharacterLootAddonHistory? Reduce(WorkspaceItemRemoved removed, CharacterLootAddonHistory? current) => null;
    public static CharacterLootAddonHistory? Reduce(CharacterRemovedWithWorkspace removed, CharacterLootAddonHistory? current) => null;

    public static CharacterLootAddonHistory Reduce(CharacterLootAddonEvidenceRecorded recorded, CharacterLootAddonHistory? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), recorded.WorkspaceId, Keep((current?.Entries ?? []).Concat(recorded.Entries)));

    internal static LootAddonEntry[] Keep(IEnumerable<LootAddonEntry> evidence)
    {
        var ordered = evidence.DistinctBy(entry => entry.RecordId, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(entry => entry.Date, StringComparer.Ordinal).ThenBy(entry => entry.RecordId, StringComparer.Ordinal).ToArray();
        return [.. ordered.Where(entry => !entry.IsSoftReserve).Take(MaxAwards), .. ordered.Where(entry => entry.IsSoftReserve).Take(MaxReserves)];
    }
}

[ReadModel]
public sealed record LootAddonItemLinks(CharacterId CharacterId, WorkspaceId WorkspaceId, int[] ItemIds)
{
    public static ISubject<IEnumerable<LootAddonItemLinks>> LootAddonItemsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterLootAddonHistory>(row => row.WorkspaceId == workspaceId)
            .Select(rows => rows.Select(row => new LootAddonItemLinks(row.Id, row.WorkspaceId,
                [.. row.Entries.Where(entry => !entry.IsSoftReserve).Select(entry => entry.ItemId).Distinct()])))
            .AsLiveQuery();
}
