using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations.given;

public abstract class two_workspaces_with_scans : two_workspaces
{
    protected const int OwnItem = 81501;
    protected const int ForeignItem = 81502;
    protected const int LegacyItem = 81503;
    protected static readonly MarketKey _market = MarketKey.For("us", "forever", "neutral");

    void Establish()
    {
        Instance(_granted.Value, new WorkspaceContents(_granted, false, [_ownCharacter.Value], []));
        Instance(_foreign.Value, new WorkspaceContents(_foreign, false, [_foreignCharacter.Value], []));
        Rows<CharacterProfessionRecords>();
        Rows(Scan(_granted, OwnItem), Scan(_foreign, ForeignItem));
        Rows(new ItemSourceObservations(MarketItemId.For(_market, LegacyItem), _market, LegacyItem, [Quote()]));
    }

    static WorkspaceItemScan Scan(WorkspaceId workspace, int itemId) =>
        new(WorkspaceScanItemId.For(workspace, _market, itemId), workspace, _market, itemId, [Quote()]);

    // Each item is a below-typical candidate if the query is allowed to use its scan.
    static AuctionSourceObservation Quote() => new(AuctionatorScanProvider.Id, false, "Scan realm", AuctionatorScanProvider.SchemaVersion,
        FactTypes.Observed, _observedAt, _observedAt.AddDays(-6), _observedAt, 100, 100, 10,
        [.. Enumerable.Range(1, 6).Reverse().Select(day => new PricePoint(_observedAt.AddDays(-day), 1000, 1000)), new(_observedAt, 100, 100)]);
}
