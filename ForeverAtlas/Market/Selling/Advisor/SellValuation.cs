using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;

namespace ForeverAtlas.Market.Selling.Advisor;

internal record SellPriceEvidence(string? Market, ItemPrice? Quote, SellFeeEvidence? Fees, SellVendorEvidence? Vendor);

internal static class SellValuation
{
    internal const long MaxSafeCopper = 9_007_199_254_740_991;

    internal static SellAdvice Evaluate(SellStack stack, SellPriceEvidence prices, SellThreshold threshold, DateTimeOffset now)
    {
        var advice = CreateAdvice(stack, prices);
        if (stack.Protection.IsProtected) return advice with
        {
            Decision = SellDecision.Keep, Reasons = [.. stack.Protection.Reasons()], Protection = stack.Protection
        };
        if (!stack.IsCurrent(now)) return Unknown(advice, "The holding is stale or undated; refresh the inventory observation.");
        if (prices.Market is null) return Unknown(advice, "The character's market scope is unknown.");
        if (advice.Auction is not { } quote) return Unknown(advice, "No auction observation in the character's market; liquidity is unknown.");
        var maxAge = TimeSpan.FromHours(threshold.MaxAgeHours);
        if (RejectQuote(quote, threshold.IncludeFixture, now, maxAge) is { } refusal) return Unknown(advice, refusal);

        var stockExpiry = stack.Holding.ObservedAt!.Value.AddDays(Knowledge.StaleAfterDays);
        var quoteExpiry = quote.ObservedAt + maxAge;
        advice = advice with { EvidenceExpiresAt = stockExpiry < quoteExpiry ? stockExpiry : quoteExpiry };
        return NeverPostBound(Compare(advice, quote, threshold), stack);
    }

    // A stack observed as bound cannot be listed, so it is never Post. Vendor advice stands, and unknown binding
    // changes nothing: most sources do not record it (ADR 0128).
    static SellAdvice NeverPostBound(SellAdvice advice, SellStack stack) =>
        stack.Bound == true && advice.Decision == SellDecision.Post
            ? advice with
            {
                Decision = SellDecision.Unknown, CacheReasonCode = null, ProceedsCopper = null,
                Reasons = ["Observed as bound to this character, so it cannot be posted on the auction house."]
            }
            : advice;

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

    internal static string? RejectQuote(SellQuote quote, bool includeFixture, DateTimeOffset now, TimeSpan maxAge)
    {
        if (quote.IsFixture && !includeFixture) return "Synthetic fixture quotes are excluded.";
        if (!quote.IsFixture && quote.FactType is not (FactTypes.Observed or FactTypes.Official or FactTypes.Community))
            return "The auction quote is not backed by an accepted observation.";
        return quote.ObservedAt > now || now - quote.ObservedAt >= maxAge ? "The auction observation is stale or in the future." : null;
    }

    static SellAdvice Compare(SellAdvice advice, SellQuote quote, SellThreshold threshold)
    {
        var noSupply = quote.Listings == 0 || quote.AvailableQuantity == 0;
        var vendor = quote.IsFixture ? null : StackValue(advice.Vendor?.UnitCopper, advice.Quantity);
        if (quote.AskCopper is null && noSupply)
            return vendor is { } fallback
                ? Vendor(advice, fallback, "no-supply", "The fresh auction observation explicitly shows no listings or units; use the observed vendor value.")
                : Unknown(advice, "No listings or units were reported, and no usable real vendor comparison is available.");
        if (quote.AskCopper is not > 0 || noSupply)
            return Unknown(advice, "There is no usable current ask; liquidity is unknown.");
        if (Rank(quote.Confidence) < Rank(threshold.MinimumConfidence))
            return Unknown(advice, "The auction confidence is below the workspace minimum.");
        return PriceAuction(advice, quote, vendor);
    }

    static SellAdvice PriceAuction(SellAdvice advice, SellQuote quote, long? vendor)
    {
        // Do not target a reference above the current ask. Neither number is a sale or evidence of demand.
        var ask = quote.AskCopper!.Value;
        var unit = quote.ReferenceCopper is > 0 ? Math.Min(quote.ReferenceCopper.Value, ask) : ask;
        if (StackValue(unit, advice.Quantity) is not { } gross) return Unknown(advice, "The stack price is outside the supported range.");
        advice = advice with { AuctionUnitCopper = unit };
        if (advice.Fees is not { } fees)
            return Unknown(advice, "No auction-house cut could be estimated for this market.");
        var afterCut = AuctionFeeAssumptions.AfterCut(gross, fees.CutBasisPoints);
        return ChooseOutlet(advice with { AfterCutCopper = afterCut }, afterCut, fees.DepositCopper, vendor);
    }

    static SellAdvice ChooseOutlet(SellAdvice advice, long afterCut, long? deposit, long? vendor)
    {
        var net = afterCut - deposit;
        if (vendor is { } proceeds && proceeds > (net ?? afterCut))
            return net.HasValue
                ? Vendor(advice, proceeds, "beats-net", "The observed vendor value exceeds net auction proceeds.")
                : Vendor(advice, proceeds, "beats-upper-bound", "The observed vendor value exceeds auction proceeds even before any deposit loss.");
        if ((net ?? afterCut) <= 0) return Unknown(advice, "No positive net auction proceeds are supported by the fee evidence.");
        if (net is null && vendor is not null) return Unknown(advice, "Unknown deposit loss prevents a net comparison with the vendor.");
        return advice with
        {
            Decision = SellDecision.Post,
            CacheReasonCode = "fresh-ask",
            ProceedsCopper = net,
            Reasons = [net is null ? "Fresh qualifying ask after the estimated cut; net proceeds are unknown without a deposit estimate."
                : "Fresh qualifying ask supports a positive after-fee scenario; a sale is not guaranteed."]
        };
    }

    static SellAdvice Unknown(SellAdvice advice, string reason) => advice with { Reasons = [reason] };

    static SellAdvice Vendor(SellAdvice advice, long proceeds, string code, string reason) =>
        advice with { Decision = SellDecision.Vendor, Reasons = [reason], ProceedsCopper = proceeds, CacheReasonCode = code };

    static long? StackValue(long? unit, int quantity) => (decimal?)unit * quantity is > 0 and <= MaxSafeCopper
        ? unit!.Value * quantity : null;

    internal static int Rank(string confidence) => confidence switch
    {
        ConfidenceClasses.High => 3, ConfidenceClasses.Medium => 2, ConfidenceClasses.Low => 1, _ => 0
    };
}
