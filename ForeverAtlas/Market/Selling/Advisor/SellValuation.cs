using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Localization;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;

namespace ForeverAtlas.Market.Selling.Advisor;

internal record SellPriceEvidence(string? Market, ItemPrice? Quote, SellFeeEvidence? Fees, SellVendorEvidence? Vendor);

internal static class SellValuation
{
    internal const long MaxSafeCopper = 9_007_199_254_740_991;

    internal static SellAdvice Evaluate(SellStack stack, SellPriceEvidence prices, SellThreshold threshold, DateTimeOffset now, bool vendorCapture = false)
    {
        var advice = CreateAdvice(stack, prices);
        if (stack.Protection.IsProtected) return advice with
        {
            Decision = SellDecision.Keep, Reasons = [.. stack.Protection.Reasons()], Protection = stack.Protection
        };
        if (!stack.IsCurrent(now)) return Unknown(advice, SellReasons.StaleHolding());
        var comparison = CompareMarket(advice, stack.Holding.ObservedAt!.Value, threshold, now);
        if (stack.Bound != true) return comparison;
        if (!vendorCapture) return VendorForBoundStack(comparison, stack, now);

        // The capture view reports the comparison as evidence, not a recommendation for bound stock.
        return comparison.Decision == SellDecision.Post
            ? Unknown(comparison with { Decision = SellDecision.Unknown, CacheReasonCode = null, ProceedsCopper = null },
                SellReasons.BoundToCharacter())
            : comparison;
    }

    static SellAdvice CompareMarket(SellAdvice advice, DateTimeOffset observedAt, SellThreshold threshold, DateTimeOffset now)
    {
        if (advice.Market is null) return Unknown(advice, SellReasons.MarketUnknown());
        if (advice.Auction is not { } quote) return Unknown(advice, SellReasons.NoAuctionObservation());
        var maxAge = TimeSpan.FromHours(threshold.MaxAgeHours);
        if (RejectQuote(quote, threshold.IncludeFixture, now, maxAge) is { } refusal) return Unknown(advice, refusal);

        var stockExpiry = observedAt.AddDays(Knowledge.StaleAfterDays);
        var quoteExpiry = quote.ObservedAt + maxAge;
        advice = advice with { EvidenceExpiresAt = stockExpiry < quoteExpiry ? stockExpiry : quoteExpiry };
        return Compare(advice, quote, threshold);
    }

    static SellAdvice VendorForBoundStack(SellAdvice comparison, SellStack stack, DateTimeOffset now)
    {
        var advice = comparison with { AuctionUnitCopper = null, AfterCutCopper = null };
        var vendor = advice.Vendor is { UnitCopper: > 0 } recorded && recorded.RecordedAt <= now
            ? recorded : stack.CapturedVendor(advice.Market);
        if (advice.Decision == SellDecision.Vendor && advice.Vendor == vendor) return advice;

        advice = advice with
        {
            Auction = advice.Auction?.IsFixture == true ? null : advice.Auction,
            Vendor = vendor, CacheReasonCode = null, EvidenceExpiresAt = null, ProceedsCopper = null,
            Decision = SellDecision.Unknown
        };
        // The existing addon recommendation contract requires an auction comparison as evidence for vendor advice.
        // Bound-only vendor valuations stay in the app; no unsupported reason code is exported.
        return StackValue(vendor?.UnitCopper, advice.Quantity) is { } proceeds
            ? advice with { Decision = SellDecision.Vendor, ProceedsCopper = proceeds, Reasons = [SellReasons.VendorForBound()] }
            : Unknown(advice, SellReasons.BoundWithoutVendorPrice());
    }

    static SellAdvice CreateAdvice(SellStack stack, SellPriceEvidence prices)
    {
        // Keep rejected quotes in the result as provenance, never use them to compute proceeds.
        var quote = prices.Quote;
        var evidence = quote is null ? null : new SellQuote(quote.AskCopper, quote.SupportedReference(), quote.ReferenceMethod,
            quote.ProviderId.Value, quote.FactType, quote.Confidence, quote.ObservedAt,
            quote.IsFixture || quote.FactType == FactTypes.Fixture, quote.Listings, quote.AvailableQuantity) { HistoryDepth = quote.HistoryDepth() };
        var label = quote?.ItemName;
        return new(stack.Character.Id, stack.Character.Name.Value, stack.ItemId,
            string.IsNullOrWhiteSpace(label) ? $"Item {stack.ItemId}" : label, stack.Number, stack.Quantity, stack.Holding.Location,
            stack.Holding.ObservedAt, stack.Holding.Knowledge, stack.Source, prices.Market, SellDecision.Unknown, [],
            evidence, prices.Fees, prices.Vendor, null, null, null, null);
    }

    internal static EvidenceNote? RejectQuote(SellQuote quote, bool includeFixture, DateTimeOffset now, TimeSpan maxAge)
    {
        if (quote.IsFixture && !includeFixture) return SellReasons.FixtureExcluded();
        if (!quote.IsFixture && quote.FactType is not (FactTypes.Observed or FactTypes.Official or FactTypes.Community))
            return SellReasons.QuoteNotAccepted();
        return quote.ObservedAt > now || now - quote.ObservedAt >= maxAge ? SellReasons.QuoteStale() : null;
    }

    static SellAdvice Compare(SellAdvice advice, SellQuote quote, SellThreshold threshold)
    {
        var noSupply = quote.Listings == 0 || quote.AvailableQuantity == 0;
        var vendor = quote.IsFixture ? null : StackValue(advice.Vendor?.UnitCopper, advice.Quantity);
        if (quote.AskCopper is null && noSupply)
            return vendor is { } fallback
                ? Vendor(advice, fallback, "no-supply", SellReasons.NoSupplyUseVendor())
                : Unknown(advice, SellReasons.NoSupplyNoVendor());
        if (quote.AskCopper is not > 0 || noSupply)
            return Unknown(advice, SellReasons.NoUsableAsk());
        if (Rank(quote.Confidence) < Rank(threshold.MinimumConfidence))
            return Unknown(advice, SellReasons.ConfidenceTooLow());
        return PriceAuction(advice, quote, vendor);
    }

    static SellAdvice PriceAuction(SellAdvice advice, SellQuote quote, long? vendor)
    {
        // Do not target a reference above the current ask. Neither number is a sale or evidence of demand.
        var ask = quote.AskCopper!.Value;
        var unit = quote.ReferenceCopper is > 0 ? Math.Min(quote.ReferenceCopper.Value, ask) : ask;
        if (StackValue(unit, advice.Quantity) is not { } gross) return Unknown(advice, SellReasons.PriceOutOfRange());
        advice = advice with { AuctionUnitCopper = unit };
        if (advice.Fees is not { } fees)
            return Unknown(advice, SellReasons.NoCutEstimate());
        var afterCut = AuctionFeeAssumptions.AfterCut(gross, fees.CutBasisPoints);
        return ChooseOutlet(advice with { AfterCutCopper = afterCut }, afterCut, fees.DepositCopper, vendor);
    }

    static SellAdvice ChooseOutlet(SellAdvice advice, long afterCut, long? deposit, long? vendor)
    {
        var net = afterCut - deposit;
        if (vendor is { } proceeds && proceeds > (net ?? afterCut))
            return net.HasValue
                ? Vendor(advice, proceeds, "beats-net", SellReasons.VendorBeatsNet())
                : Vendor(advice, proceeds, "beats-upper-bound", SellReasons.VendorBeatsUpperBound());
        if ((net ?? afterCut) <= 0) return Unknown(advice, SellReasons.NoPositiveProceeds());
        if (net is null && vendor is not null) return Unknown(advice, SellReasons.UnknownDeposit());
        return advice with
        {
            Decision = SellDecision.Post,
            CacheReasonCode = "fresh-ask",
            ProceedsCopper = net,
            Reasons = [net is null ? SellReasons.PostNetUnknown() : SellReasons.PostPositive()]
        };
    }

    static SellAdvice Unknown(SellAdvice advice, EvidenceNote reason) => advice with { Reasons = [reason] };

    static SellAdvice Vendor(SellAdvice advice, long proceeds, string code, EvidenceNote reason) =>
        advice with { Decision = SellDecision.Vendor, Reasons = [reason], ProceedsCopper = proceeds, CacheReasonCode = code };

    static long? StackValue(long? unit, int quantity) => (decimal?)unit * quantity is > 0 and <= MaxSafeCopper
        ? unit!.Value * quantity : null;

    internal static int Rank(string confidence) => confidence switch
    {
        ConfidenceClasses.High => 3, ConfidenceClasses.Medium => 2, ConfidenceClasses.Low => 1, _ => 0
    };
}
