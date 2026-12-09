using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Portfolio.Positions;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Portfolio.Trading;

/// <summary>
/// Records a purchase or sale the user made in game. It records what happened; it never buys, posts or cancels anything.
/// </summary>
[Command]
public record RecordManualTrade(
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    ItemKey ItemId,
    TradeItemName ItemName,
    TradeSide Side,
    TradeQuantity Quantity,
    Copper UnitPriceCopper,
    Copper FeesCopper,
    DateTimeOffset? TradedAt,
    TradeNote? Note) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? PositionId.For(WorkspaceId, MarketKey, ItemId?.Value ?? 0)
        : EventSourceId.Unspecified;

    public Result<ManualTradeRecorded, ValidationResult> Handle(Position? position, TimeProvider clock)
    {
        if (Side == TradeSide.Sell && Quantity.Value > (position?.Quantity ?? 0))
        {
            return ValidationResult.Error(
                "You cannot record selling more than the position holds. Record the purchase first.", [nameof(Quantity)], state: "exceeds-holding");
        }

        var now = clock.GetUtcNow();
        return new ManualTradeRecorded(
            WorkspaceId, MarketKey, ItemId?.Value ?? 0, ItemName.Value.Trim(), Side, Quantity.Value, UnitPriceCopper?.Value ?? 0L, FeesCopper?.Value ?? 0L,
            TradedAt is { } tradedAt && tradedAt <= now ? tradedAt.ToUniversalTime() : now,
            string.IsNullOrWhiteSpace(Note?.Value) ? null : Note!.Value.Trim());
    }
}

public class RecordManualTradeValidator : CommandValidator<RecordManualTrade>
{
    // Ten million gold per unit and a million units: beyond these an entry is a typing mistake.
    const long MaxCopper = 100_000_000_000;
    const long MaxQuantity = 1_000_000;

    public RecordManualTradeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MarketKey).NotNull().NotEqual(MarketKey.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RecordManualTrade.ItemId));
        RuleFor(command => command.ItemName == null ? null : command.ItemName.Value)
            .NotEmpty().MaximumLength(120)
            .OverridePropertyName(nameof(RecordManualTrade.ItemName));
        RuleFor(command => command.Side).IsInEnum();
        RuleFor(command => command.Quantity == null ? 0L : command.Quantity.Value).InclusiveBetween(1, MaxQuantity)
            .OverridePropertyName(nameof(RecordManualTrade.Quantity));
        RuleFor(command => command.UnitPriceCopper == null ? 0L : command.UnitPriceCopper.Value)
            .InclusiveBetween(1, MaxCopper)
            .OverridePropertyName(nameof(RecordManualTrade.UnitPriceCopper));
        RuleFor(command => command.FeesCopper == null ? 0L : command.FeesCopper.Value)
            .InclusiveBetween(0, MaxCopper)
            .OverridePropertyName(nameof(RecordManualTrade.FeesCopper));
        RuleFor(command => command.Note == null ? null : command.Note.Value).MaximumLength(500)
            .OverridePropertyName(nameof(RecordManualTrade.Note));
    }
}
