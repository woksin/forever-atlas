using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.Adding;

[Command]
public record AddWatchlistItem(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId)
        : EventSourceId.Unspecified;

    // Watching an item that is already watched is accepted and records nothing.
    public IEnumerable<ItemAddedToWatchlist> Handle(WatchlistEntry? existing) =>
        existing is not null ? [] : [new(WorkspaceId, MarketKey, ItemId)];
}

public class AddWatchlistItemValidator : CommandValidator<AddWatchlistItem>
{
    public AddWatchlistItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}
