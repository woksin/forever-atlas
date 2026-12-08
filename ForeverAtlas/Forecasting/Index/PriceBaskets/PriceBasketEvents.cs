using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Forecasting.Index.PriceBaskets;

/// <summary>
/// One item of a basket with its weight. Weights are relative; the index divides by their sum.
/// </summary>
public record BasketItem(PriceItemKey Item, decimal Weight);

/// <summary>
/// A version of a fixed basket was published. The items, weights, base period and policy of a version never change;
/// changing any of them is a new version, so a published index can always be reproduced from its version.
/// </summary>
[OwnedBy(EventOwnership.Global)]
[EventType("price-basket-defined")]
public record PriceBasketDefined(
    string Name,
    IEnumerable<BasketItem> Items,
    DateTimeOffset BasePeriodStart,
    DateTimeOffset BasePeriodEnd,
    MissingDataPolicy Policy,
    int Version);
