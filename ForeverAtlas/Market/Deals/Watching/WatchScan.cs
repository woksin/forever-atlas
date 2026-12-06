using System.Globalization;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.SavedPrices;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Preferences;

namespace ForeverAtlas.Market.Deals.Watching;

/// <summary>An item's workspace-imported summaries, or its synthetic summaries in a demo market.</summary>
internal record WatchScan(int ItemId, AuctionSourceObservation[] Sources)
{
    internal WatchMatch? Match(BuyRule rule, string? name, bool fixture, DateTimeOffset now)
    {
        var quote = LatestQuote(rule.PriceBasis, fixture, now);
        if (quote is not { MinAskCopper: { } ask }) return null;
        var quantity = StackQuantity(quote);
        if (quantity < rule.MinimumQuantity) return null;

        var reference = ReferenceForRule(rule, quote);
        if (rule.Ceiling(reference) is not { } ceiling || ask > ceiling) return null;

        var key = string.Create(CultureInfo.InvariantCulture,
            $"{ItemId}:{quote.ProviderId.Value}:{quote.ObservedAt.UtcTicks}:{quote.RetrievedAt.UtcTicks}:{ask}:{ceiling}:{quantity}:{rule.Scope.Key("buy")}:{rule.PriceBasis}:{rule.MinimumQuantity}:{rule.Purpose}");
        var signal = new DealWatchSignal(key, ItemId, name, quote.ProviderId.Value, quote.ObservedAt,
            quote.FactType == FactTypes.Inferred, false, fixture, ask, ceiling, reference, quantity, rule, null);
        return new(signal, ResaleReference(quote, signal));
    }

    AuctionSourceObservation? LatestQuote(string basis, bool fixture, DateTimeOffset now) => Sources
        .Where(source => source.IsFixture == fixture && OwnScanSources.Includes(source.ProviderId, source.IsFixture, fixture) &&
            IsPriced(source) && IsObservedBy(source, now))
        .Where(source => basis != BuyRule.ScanMedian || MedianAsk(source) is not null)
        .OrderByDescending(source => source.FactType != FactTypes.Inferred).ThenByDescending(source => source.ObservedAt)
        .ThenBy(source => source.ProviderId.Value, StringComparer.Ordinal).FirstOrDefault();

    static bool IsPriced(AuctionSourceObservation quote) =>
        quote.MinAskCopper is > 0 and <= BuyRule.MaximumCopper && (quote.Quantity is null or > 0);

    static bool IsObservedBy(AuctionSourceObservation quote, DateTimeOffset now) =>
        quote.ObservedAt > DateTimeOffset.UnixEpoch && quote.ObservedAt <= now && quote.RetrievedAt <= now;

    static long? StackQuantity(AuctionSourceObservation quote) =>
        quote.ProviderId.Value == AuctioneerScanProvider.Id && quote.MinimumAskStackQuantity is > 0 and <= int.MaxValue
            ? quote.MinimumAskStackQuantity : null;

    static long? MedianAsk(AuctionSourceObservation quote) => quote.MedianAskCopper is > 0 and <= BuyRule.MaximumCopper &&
        quote.MedianAskCopper >= quote.MinAskCopper ? quote.MedianAskCopper : null;

    static long? ReferenceForRule(BuyRule rule, AuctionSourceObservation quote) => rule.PriceBasis switch
    {
        BuyRule.ScanMedian => MedianAsk(quote),
        BuyRule.EarlierTypical => ScanQuote.TypicalPrice(quote),
        _ => null,
    };

    static WatchReference? ResaleReference(AuctionSourceObservation quote, DealWatchSignal signal)
    {
        if (MedianAsk(quote) is { } median && median > signal.AskCopper) return new(BuyRule.ScanMedian, median);
        var typical = signal.Rule.PriceBasis == BuyRule.EarlierTypical ? signal.ReferenceCopper : ScanQuote.TypicalPrice(quote);
        return typical is { } price && price > signal.AskCopper ? new(BuyRule.EarlierTypical, price) : null;
    }
}

internal record WatchReference(string Basis, long Copper);

internal record WatchMatch(DealWatchSignal Signal, WatchReference? Resale)
{
    internal DealWatchSignal WithResale(MarketKey market, AuctionFeeEstimates? fees) => Resale is null || fees is null
        ? Signal : Signal with { Resale = EstimateResale(Resale, fees.For(market.Value, Signal.ItemId, 1, fixture: Signal.IsFixture)) };

    DealWatchResale EstimateResale(WatchReference resale, SellFeeEvidence fee)
    {
        // One-unit resale scenario, not a sale or an estimate of an unknown listing's total.
        var afterCut = AuctionFeeAssumptions.AfterCut(resale.Copper, fee.CutBasisPoints);
        return new(resale.Basis, resale.Copper, fee.CutBasisPoints, fee.DepositCopper, afterCut - (fee.DepositCopper ?? 0) - Signal.AskCopper);
    }
}
