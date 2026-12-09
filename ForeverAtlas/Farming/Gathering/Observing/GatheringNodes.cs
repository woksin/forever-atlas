using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Gathering.Observing;

public record GatheringItem(int ItemId, int Quantity);

public record GatheringNodeReceipt(string Id, string Kind, string? NodeName, string Zone, int? MapId, int? X, int? Y,
    DateTimeOffset At, GatheringItem[] Items)
{
    public const int MaximumItems = 16;

    internal bool IsValid(DateTimeOffset observedAt) => Id is not null && ExportedTalents.IsPlainText(Id, 80) &&
        Kind is ("herb" or "ore" or "skinning") && (NodeName is null || ExportedTalents.IsPlainText(NodeName, 128)) &&
        Zone is not null && ExportedTalents.IsPlainText(Zone, 128) && At > DateTimeOffset.UnixEpoch && At <= observedAt &&
        (MapId is null or > 0) && ((X is null && Y is null) || (MapId > 0 && X is >= 0 and <= 200 && Y is >= 0 and <= 200)) &&
        Items is { Length: > 0 and <= MaximumItems } && Items.All(item => item is { ItemId: > 0, Quantity: > 0 and <= 1_000_000 }) &&
        Items.DistinctBy(item => item.ItemId).Count() == Items.Length;
}

public record ExportedGatheringNodes(int Version, DateTimeOffset ObservedAt, GatheringNodeReceipt[] Rows)
{
    public const int MaximumRows = 96;

    internal bool IsValid() => Version == 1 && ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is not null && row.IsValid(ObservedAt)) && Rows.DistinctBy(row => row.Id).Count() == Rows.Length;

    internal ExportedGatheringNodes Merge(ExportedGatheringNodes? prior) => prior is null ? this : new(1,
        ObservedAt > prior.ObservedAt ? ObservedAt : prior.ObservedAt,
        [.. prior.Rows.Concat(Rows).OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal)
            .DistinctBy(row => row.Id).Take(MaximumRows)]);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gathering-nodes-observed")]
public record GatheringNodesObserved(ImportBatchId ImportBatchId, ExportedGatheringNodes Evidence);

public record GatheringReceiptView(string CharacterName, GatheringNodeReceipt Receipt, FarmSessionId? SessionId, DateTimeOffset? SessionStartedAt);
public record GatheringSpot(int MapId, int X, int Y, int Receipts);
public record GatheringYield(int ItemId, long Quantity);

[ReadModel]
public record GatheringZone(PlaceZone Zone, int Receipts, GatheringSpot[] Spots, GatheringYield[] Yield, GatheringReceiptView[] Recent)
{
    public static async Task<IEnumerable<GatheringZone>> GatheringNodesInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false }) return [];
        var now = clock.GetUtcNow();
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null && !character.IsDemo);
        var sessions = (await models.Current<FarmSession>(session => session.WorkspaceId == workspaceId && !session.IsSample))
            .Where(session => session.CharacterId is not null).ToLookup(session => session.CharacterId!);
        return characters.SelectMany(character => (character.GatheringNodes?.Rows ?? []).Where(receipt => receipt.At <= now)
            .Select(receipt => Link(character.Name.Value, receipt, sessions[character.Id], now)))
            .GroupBy(row => row.Receipt.Zone).OrderBy(group => group.Key, StringComparer.Ordinal).Select(Summarize).ToArray();
    }

    static GatheringReceiptView Link(string name, GatheringNodeReceipt receipt, IEnumerable<FarmSession> sessions, DateTimeOffset now)
    {
        // More than one matching session cannot attribute the receipt; do not count its yield on either.
        var matching = sessions.Where(session => receipt.At >= session.StartedAt && receipt.At <= (session.EndedAt ?? now)).Take(2).ToArray();
        return matching.Length == 1 ? new(name, receipt, matching[0].Id, matching[0].StartedAt) : new(name, receipt, null, null);
    }

    static GatheringZone Summarize(IGrouping<string, GatheringReceiptView> zone) => new(zone.Key, zone.Count(),
        [.. zone.Select(view => view.Receipt).Where(row => row.MapId.HasValue && row.X.HasValue && row.Y.HasValue)
            .GroupBy(row => (MapId: row.MapId!.Value, X: row.X!.Value, Y: row.Y!.Value))
            .OrderByDescending(spot => spot.Count()).ThenBy(spot => spot.Key.MapId).ThenBy(spot => spot.Key.X).ThenBy(spot => spot.Key.Y)
            .Select(spot => new GatheringSpot(spot.Key.MapId, spot.Key.X, spot.Key.Y, spot.Count()))],
        [.. zone.SelectMany(view => view.Receipt.Items).GroupBy(item => item.ItemId).OrderBy(group => group.Key)
            .Select(group => new GatheringYield(group.Key, group.Sum(item => (long)item.Quantity)))],
        [.. zone.OrderByDescending(view => view.Receipt.At).ThenBy(view => view.Receipt.Id, StringComparer.Ordinal).Take(30)]);
}
