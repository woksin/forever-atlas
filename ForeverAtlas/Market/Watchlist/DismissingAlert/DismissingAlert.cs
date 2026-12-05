using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.DismissingAlert;

/// <summary>Acknowledges the shown observation and optionally snoozes the item for future observations.</summary>
[Command]
public record DismissWatchlistAlert(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, string ObservationKey, bool Snooze)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId)
        : EventSourceId.Unspecified;

    public async Task<Result<IEnumerable<WatchlistAlertDismissed>, ValidationResult>> Handle(
        WatchlistEntry? entry, AlertDismissals? dismissals, IDecisionReads reads, TimeProvider clock)
    {
        if (entry is null || !AlertRules.HasThreshold(entry))
        {
            return ValidationResult.Error("The item no longer has a watchlist threshold.", [nameof(ItemId)], state: "no-threshold");
        }

        var price = (await reads.Get<ItemPrice>(MarketItemId.For(MarketKey, ItemId).Value)).Instance;
        if (price is null || price.MarketKey != MarketKey || price.ItemId != ItemId || AlertRules.ObservationKey(price) != ObservationKey)
        {
            return AlertChanged();
        }

        var isFixture = AlertRules.IsFixture(price);
        var dismissal = dismissals?.For(isFixture);
        if (dismissal?.Covers(price.ObservedAt) == true)
        {
            return Result<IEnumerable<WatchlistAlertDismissed>, ValidationResult>.Success([]);
        }

        var now = clock.GetUtcNow();
        if (AlertRules.State(entry, price, dismissal, now) != AlertState.Triggered)
        {
            return AlertChanged();
        }

        return Result<IEnumerable<WatchlistAlertDismissed>, ValidationResult>.Success(
            [new(WorkspaceId, MarketKey, isFixture, price.ObservedAt, Snooze ? now + AlertRules.SnoozeFor : null)]);
    }

    static ValidationResult AlertChanged() =>
        ValidationResult.Error("The observation is no longer an active alert.", [nameof(ObservationKey)], state: "alert-changed");
}

public class DismissWatchlistAlertValidator : CommandValidator<DismissWatchlistAlert>
{
    public DismissWatchlistAlertValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.ObservationKey).NotEmpty().MaximumLength(64);
    }
}
