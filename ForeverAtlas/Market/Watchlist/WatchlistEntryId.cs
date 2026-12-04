using System.Globalization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist;

/// <summary>
/// Identity of one watched item: a workspace, a market scope and an item. Thresholds are prices, so they belong to one market.
/// </summary>
public record WatchlistEntryId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly WatchlistEntryId NotSet = new(Guid.Empty);

    public static WatchlistEntryId For(WorkspaceId workspaceId, MarketKey marketKey, int itemId) =>
        new(MarketIdentifier.For("watch", workspaceId.Value.ToString("N"), marketKey.Value, itemId.ToString(CultureInfo.InvariantCulture)));

    public static implicit operator WatchlistEntryId(Guid value) => new(value);
}
