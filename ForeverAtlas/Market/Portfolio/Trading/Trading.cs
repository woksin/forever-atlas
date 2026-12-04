using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Market.Portfolio.Positions;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Portfolio.Trading;

/// <summary>
/// Records a purchase or sale the user made in game. It records what happened; it never buys, posts or cancels anything.
/// </summary>
[Command]
public record RecordManualTrade(
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    TradeSide Side,
    long Quantity,
    long UnitPriceCopper,
    long FeesCopper,
    DateTimeOffset? TradedAt,
    string? Note) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && MarketKey is not null
        ? PositionId.For(WorkspaceId, MarketKey, ItemId)
        : EventSourceId.Unspecified;

    public Result<ManualTradeRecorded, ValidationResult> Handle(Position? position, TimeProvider clock)
    {
        if (Side == TradeSide.Sell && Quantity > (position?.Quantity ?? 0))
        {
            return ValidationResult.Error(
                "You cannot record selling more than the position holds. Record the purchase first.", [nameof(Quantity)], state: "exceeds-holding");
        }

        var now = clock.GetUtcNow();
        return new ManualTradeRecorded(
            WorkspaceId, MarketKey, ItemId, ItemName.Trim(), Side, Quantity, UnitPriceCopper, FeesCopper,
            TradedAt is { } tradedAt && tradedAt <= now ? tradedAt.ToUniversalTime() : now,
            string.IsNullOrWhiteSpace(Note) ? null : Note.Trim());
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
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.ItemName).NotEmpty().MaximumLength(120);
        RuleFor(command => command.Side).IsInEnum();
        RuleFor(command => command.Quantity).InclusiveBetween(1, MaxQuantity);
        RuleFor(command => command.UnitPriceCopper).InclusiveBetween(1, MaxCopper);
        RuleFor(command => command.FeesCopper).InclusiveBetween(0, MaxCopper);
        RuleFor(command => command.Note).MaximumLength(500);
    }
}
