using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.SourceObservations;

namespace ForeverAtlas.Progression.Gear.Targets.ReadingBoard;

/// <summary>The minimum and reported median unit asks from the same snapshot, not a sale or a valuation.</summary>
public record GearTargetAsk(long MinimumCopper, long? MedianCopper, DateTimeOffset ObservedAt, string Provider, string FactType, bool IsFixture)
{
    internal static GearTargetAsk? From(IEnumerable<AuctionSourceObservation> sources, bool demo, DateTimeOffset now)
    {
        var quote = sources.Where(source => source.IsFixture == demo && source.ObservedAt <= now && source.MinAskCopper is > 0 &&
                source.Quantity is null or > 0 && (source.IsFixture || source.FactType is FactTypes.Official or FactTypes.Observed or FactTypes.Community))
            .OrderByDescending(source => source.ObservedAt).ThenBy(source => source.ProviderId.Value, StringComparer.Ordinal).FirstOrDefault();
        return quote?.MinAskCopper is { } minimum
            ? new(minimum, quote.MedianAskCopper >= minimum ? quote.MedianAskCopper : null,
                quote.ObservedAt, quote.ProviderId.Value, quote.FactType, quote.IsFixture)
            : null;
    }
}
