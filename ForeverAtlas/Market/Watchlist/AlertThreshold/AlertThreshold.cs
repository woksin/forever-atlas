using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.AlertThreshold;

/// <summary>
/// Sets the alert band of a watched item. A null bound clears that side; both null clears the alert.
/// </summary>
[Command]
public record SetWatchlistAlertThreshold(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, long? BelowCopper, long? AboveCopper)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId)
        : EventSourceId.Unspecified;

    public Result<WatchlistAlertThresholdSet, ValidationResult> Handle(WatchlistEntry? existing) => existing is null
        ? ValidationResult.Error("Add the item to the watchlist before setting an alert.", [nameof(ItemId)], state: "not-watched")
        : new WatchlistAlertThresholdSet(WorkspaceId, MarketKey, ItemId, BelowCopper, AboveCopper);
}

public class SetWatchlistAlertThresholdValidator : CommandValidator<SetWatchlistAlertThreshold>
{
    // Ten million gold: above this a threshold is a typing mistake, not a price.
    const long MaxCopper = 100_000_000_000;

    public SetWatchlistAlertThresholdValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.BelowCopper).InclusiveBetween(1, MaxCopper).When(command => command.BelowCopper is not null);
        RuleFor(command => command.AboveCopper).InclusiveBetween(1, MaxCopper).When(command => command.AboveCopper is not null);
        RuleFor(command => command.AboveCopper)
            .Must((command, above) => above > command.BelowCopper)
            .When(command => command.BelowCopper is not null && command.AboveCopper is not null)
            .WithMessage("The upper alert price must be above the lower alert price.");
    }
}
