using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.Removing;

[Command]
public record RemoveWatchlistItem(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId)
        : EventSourceId.Unspecified;

    // Removing an item that is not watched is accepted and records nothing.
    public IEnumerable<ItemRemovedFromWatchlist> Handle(WatchlistEntry? existing) =>
        existing is null ? [] : [new(WorkspaceId, MarketKey, ItemId)];
}

public class RemoveWatchlistItemValidator : CommandValidator<RemoveWatchlistItem>
{
    public RemoveWatchlistItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}
