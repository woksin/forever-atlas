using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.LootLog.OwnLoot;

public record OwnLootReceipt(int ItemId, DateTimeOffset At);

/// <summary>Bounded positive receipts only. A missing receipt is not proof the character did not loot the item.</summary>
public record ExportedOwnLoot(int Version, DateTimeOffset ObservedAt, OwnLootReceipt[] Rows)
{
    public const int CurrentVersion = 1;
    public const int MaximumRows = 128;

    internal bool IsValid() => Version == CurrentVersion && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is { ItemId: > 0 } && row.At > DateTimeOffset.UnixEpoch && row.At <= ObservedAt) &&
        Rows.Distinct().Count() == Rows.Length;

    internal static bool FromSupportedSource(SourceName source) => source.Value is "forever-atlas-addon" or AccountExport.WorkspaceSnapshotSource;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("own-loot-observed")]
public record OwnLootObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedOwnLoot Evidence);

[ReadModel]
public record CharacterOwnLoot(CharacterId Id, WorkspaceId WorkspaceId, ExportedOwnLoot Evidence)
{
    public static CharacterOwnLoot Reduce(OwnLootObserved observed, CharacterOwnLoot? current, EventContext context)
    {
        var evidence = observed.Evidence;
        var rows = evidence.Rows.Concat(current?.Evidence.Rows ?? []).Distinct()
            .OrderByDescending(row => row.At).ThenBy(row => row.ItemId).Take(ExportedOwnLoot.MaximumRows);
        var at = current is not null && current.Evidence.ObservedAt > evidence.ObservedAt ? current.Evidence.ObservedAt : evidence.ObservedAt;
        return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, evidence with { ObservedAt = at, Rows = [.. rows] });
    }

    public static CharacterOwnLoot? Reduce(WorkspaceItemRemoved removed, CharacterOwnLoot? current) => null;
    public static CharacterOwnLoot? Reduce(CharacterRemovedWithWorkspace removed, CharacterOwnLoot? current) => null;
}
