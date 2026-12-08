using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.Adding;

[Command]
public record AddWatchlistItem(WorkspaceId WorkspaceId, MarketKey MarketKey, ItemKey ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId?.Value ?? 0)
        : EventSourceId.Unspecified;

    // Watching an item that is already watched is accepted and records nothing.
    public IEnumerable<ItemAddedToWatchlist> Handle(WatchlistEntry? existing) =>
        existing is not null ? [] : [new(WorkspaceId, MarketKey, ItemId?.Value ?? 0)];
}

public class AddWatchlistItemValidator : CommandValidator<AddWatchlistItem>
{
    public AddWatchlistItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(AddWatchlistItem.ItemId));
    }
}
