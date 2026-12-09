using ForeverAtlas.Forecasting.Index.PriceBaskets.Listing;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets.Defining;

/// <summary>
/// Publishes a basket, or a new version of an existing one when <see cref="BasketId"/> is already defined.
/// The caller supplies the id of a new basket; the version is assigned from what is already recorded.
/// </summary>
[Command]
public record DefinePriceBasket(
    BasketId BasketId,
    BasketName Name,
    IEnumerable<BasketItem> Items,
    DateTimeOffset BasePeriodStart,
    DateTimeOffset BasePeriodEnd,
    MissingDataPolicy Policy) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => BasketId is not null ? BasketId : EventSourceId.Unspecified;

    public IEnumerable<PriceBasketDefined> Handle(PriceBasket? existing) =>
        [new(Name.Value.Trim(), [.. Items], BasePeriodStart, BasePeriodEnd, Policy, (existing?.LatestVersion ?? 0) + 1)];
}

public class DefinePriceBasketValidator : CommandValidator<DefinePriceBasket>
{
    public const int MaxItems = 20;
    public const int MaxNameLength = 80;
    public const decimal MaxWeight = 1_000_000m;
    public static readonly TimeSpan MaxBasePeriod = TimeSpan.FromDays(31);

    public DefinePriceBasketValidator()
    {
        RuleFor(command => command.BasketId).NotNull().NotEqual(BasketId.NotSet).NotEqual(DefaultPriceBasket.Id);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().Must(name => name is null || name.Trim().Length <= MaxNameLength)
            .WithMessage($"A basket name is at most {MaxNameLength} characters.")
            .OverridePropertyName(nameof(DefinePriceBasket.Name));
        RuleFor(command => command.Policy).IsInEnum();
        RuleFor(command => command.BasePeriodEnd).GreaterThan(command => command.BasePeriodStart);
        RuleFor(command => command)
            .Must(command => command.BasePeriodEnd - command.BasePeriodStart <= MaxBasePeriod)
            .WithMessage($"The base period is at most {MaxBasePeriod.TotalDays:0} days.");
        RuleFor(command => command.Items)
            .Must(items => items is not null && items.Take(MaxItems + 1).Count() is >= 1 and <= MaxItems)
            .WithMessage($"A basket holds 1 to {MaxItems} items.")
            .Must(items => items is null || items.Take(MaxItems + 1).All(item => item is not null && !string.IsNullOrWhiteSpace(item.Item?.Value)))
            .WithMessage("Every basket item needs an item key.")
            .Must(items => items is null || items.Take(MaxItems + 1).Select(item => item?.Item?.Value).Distinct().Count() == items.Take(MaxItems + 1).Count())
            .WithMessage("An item can appear in a basket only once.")
            .Must(items => items is null || items.Take(MaxItems + 1).All(item => item is not null && item.Weight > 0 && item.Weight <= MaxWeight))
            .WithMessage($"Every weight must be greater than zero and at most {MaxWeight:0}.");
    }
}
