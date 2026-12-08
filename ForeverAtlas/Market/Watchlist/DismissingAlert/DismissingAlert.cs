using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.DismissingAlert;

/// <summary>Acknowledges the shown observation and optionally snoozes the item for future observations.</summary>
[Command]
public record DismissWatchlistAlert(WorkspaceId WorkspaceId, MarketKey MarketKey, ItemKey ItemId, WatchlistObservationKey ObservationKey, bool Snooze)
    : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? WatchlistEntryId.For(WorkspaceId, MarketKey, ItemId?.Value ?? 0)
        : EventSourceId.Unspecified;

    public async Task<Result<IEnumerable<WatchlistAlertDismissed>, ValidationResult>> Handle(
        WatchlistEntry? entry, AlertDismissals? dismissals, ICommandPipeline pipeline, TimeProvider clock, CancellationToken cancellationToken)
    {
        if (entry is null || !AlertRules.HasThreshold(entry))
        {
            return ValidationResult.Error("The item no longer has a watchlist threshold.", [nameof(ItemId)], state: "no-threshold");
        }

        var itemNumber = ItemId?.Value ?? 0;
        var price = await new ReadWatchlistAlertPrice(MarketItemId.For(MarketKey, itemNumber)).Read(pipeline, cancellationToken);
        if (price is null || price.MarketKey != MarketKey || price.ItemId != itemNumber || AlertRules.ObservationKey(price) != ObservationKey.Value)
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
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(DismissWatchlistAlert.ItemId));
        RuleFor(command => command.ObservationKey == null ? null : command.ObservationKey.Value)
            .NotEmpty().MaximumLength(64)
            .OverridePropertyName(nameof(DismissWatchlistAlert.ObservationKey));
    }
}
