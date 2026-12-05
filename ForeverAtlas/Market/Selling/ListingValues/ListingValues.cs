using ForeverAtlas.Market.Analytics;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.ListingValues;

/// <summary>Estimated recovery for one listing attempt, not realized proceeds or profit after acquisition costs.</summary>
public record ListingValue(decimal? ExpectedCopper, int SampleSize, string Source, bool HasDeposit, long ProposedUnitCopper)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
}

internal sealed record ListingQuote(int ItemId, long UnitCopper, long? AskCopper, long AfterCutCopper, long? DepositCopper)
{
    internal PriceHistoryDepth? HistoryDepth { get; init; }
    internal string? Band => HistoryDepth?.IsWarmingUp == false ? ItemPriceBandHistory.BandOf(UnitCopper, AskCopper) : null;
}

internal static class ListingValueCalculator
{
    const string ItemSource = "item";
    static readonly TimeSpan _wait = TimeSpan.FromSeconds(15);

    internal static async Task<ListingValue?[]> ForQuotes(
        WorkspaceId workspaceId, ListingQuote?[] quotes, IReadModels models, DateTimeOffset now, MarketAnalyticsStore? analytics)
    {
        var listable = quotes.OfType<ListingQuote>().ToArray();
        if (listable.Length == 0) return new ListingValue?[quotes.Length];

        try
        {
            var rates = await ItemRates(workspaceId, listable, models, now, analytics);
            return [.. quotes.Select(quote => quote is not null && rates.TryGetValue(quote.ItemId, out var rate) ? Estimate(quote, rate) : null)];
        }
        catch (TimeoutException)
        {
            // Outcome evidence is optional; a timeout must not replace the original advice or comparison.
            return new ListingValue?[quotes.Length];
        }
    }

    static async Task<Dictionary<int, ItemRate>> ItemRates(
        WorkspaceId workspaceId, ListingQuote[] quotes, IReadModels models, DateTimeOffset now, MarketAnalyticsStore? analytics)
    {
        var evidence = await AuctionOutcomeHistory.Evidence(workspaceId, models).FirstAsync().Timeout(_wait);
        if (evidence.Workspace is not { IsDeleted: false, IsDemo: false }) return [];

        var items = quotes.Select(quote => quote.ItemId).ToHashSet();
        var selection = AuctionOutcomeHistory.Select(evidence, new(null, null), now);
        var outcomes = selection.Outcomes.Where(entry => entry.Item.Id is { } id && items.Contains(id)).ToLookup(entry => entry.Item.Id);
        var bandItems = quotes.Where(quote => quote.Band is not null)
            .Select(quote => quote.ItemId).Distinct().Where(id => outcomes[id].Count() >= AuctionOutcomeHistory.Minimum).ToHashSet();
        var bands = await ItemPriceBandHistory.ForItems(workspaceId, bandItems, selection, models, analytics);
        return items.ToDictionary(id => id, id => new ItemRate(
            outcomes[id].Count(entry => entry.Row.Kind == AuctionMailKind.Sale), outcomes[id].Count(), bands.GetValueOrDefault(id) ?? []));
    }

    static ListingValue Estimate(ListingQuote quote, ItemRate item)
    {
        var hasDeposit = quote.DepositCopper.HasValue;
        if (quote.HistoryDepth?.IsWarmingUp == true || item.SampleSize < AuctionOutcomeHistory.Minimum)
            return new(null, item.SampleSize, ItemSource, hasDeposit, quote.UnitCopper) { HistoryDepth = quote.HistoryDepth };

        var proposedBand = quote.Band;
        var band = item.Bands.FirstOrDefault(candidate => candidate.Band == proposedBand && candidate.SellThrough.HasValue);
        var probability = band?.SellThrough ?? (decimal)item.Sold / item.SampleSize;
        // Classic returns the deposit on sale; only an expiry or cancellation loses it.
        var expected = probability * quote.AfterCutCopper - (1m - probability) * (quote.DepositCopper ?? 0);
        return new(expected, band?.SampleSize ?? item.SampleSize, band?.Band ?? ItemSource, hasDeposit, quote.UnitCopper) { HistoryDepth = band?.HistoryDepth ?? quote.HistoryDepth };
    }

    sealed record ItemRate(int Sold, int SampleSize, PriceBandOutcomes[] Bands);
}
