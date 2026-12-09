using System.Globalization;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Sources.WorkspaceScans;

/// <summary>The validated observation this workspace imported, not an ownership claim on a shared read-model row.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("auction-scan-imported-into-workspace")]
public record AuctionScanImportedIntoWorkspace(WorkspaceId WorkspaceId, MarketSnapshotsObserved Observation);

/// <summary>The stream for one workspace's observations of one item in one market.</summary>
public record WorkspaceScanItemId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static WorkspaceScanItemId For(WorkspaceId workspaceId, MarketKey marketKey, int itemId) =>
        new(MarketIdentifier.For("workspace-scan-item", workspaceId.Value.ToString("D"), marketKey.Value,
            itemId.ToString(CultureInfo.InvariantCulture)));
}

/// <summary>Independent source histories, populated only by imports with explicit workspace ownership.</summary>
[ReadModel]
public record WorkspaceItemScan(WorkspaceScanItemId Id, WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, AuctionSourceObservation[] Sources)
{
    public static WorkspaceItemScan? Reduce(AuctionScanImportedIntoWorkspace imported, WorkspaceItemScan? current, EventContext context)
    {
        var observed = imported.Observation;
        var sources = AuctionSourceObservation.Merge(observed, current?.Sources ?? []);
        return sources is null ? current : new(new(Guid.Parse(context.EventSourceId.Value)), imported.WorkspaceId,
            observed.MarketKey, observed.ItemId, sources);
    }

    public static WorkspaceItemScan? Reduce(WorkspaceItemRemoved removed, WorkspaceItemScan? current) => null;
    public static WorkspaceItemScan? Reduce(WorkspaceScanItemRemovedWithWorkspace removed, WorkspaceItemScan? current) => null;
}
