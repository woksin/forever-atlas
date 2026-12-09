using ForeverAtlas.Market.Sources.ScanImporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Settings.Coverage.ConnectorScans;

/// <summary>
/// The last time the paired workspace received usable Auctionator asks via the Connector, independent of market observation age.
/// </summary>
[ReadModel]
[FromEvent<AuctionatorScanImportedByConnector>]
[RemovedWith<WorkspaceDeleted>]
public record AuctionatorConnectorCoverage(
    WorkspaceId Id,
    [SetFromContext<AuctionatorScanImportedByConnector>(nameof(EventContext.Occurred))] DateTimeOffset LastImportedAt)
{
    public static ISubject<IEnumerable<AuctionatorConnectorCoverage>> AuctionatorConnectorCoverageForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<AuctionatorConnectorCoverage>(coverage => coverage.Id == workspaceId);
}
