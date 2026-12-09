using System.Globalization;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Professions.Catalog;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// Everything the deal rules read, loaded once per query. The rules themselves are pure.
/// </summary>
internal record DealInputs(
    IReadOnlyDictionary<int, ScanQuote> Quotes,
    IReadOnlyDictionary<int, VendorFloorQuote> VendorFloors,
    SellFeeEvidence? Fees,
    KnownRecipes Recipes,
    Func<int, (string Name, string Category)> Label)
{
    internal Func<int, int, bool, SellFeeEvidence>? ListingFees { get; init; }
}

internal static class DealRules
{
    static readonly DealAssumption _noCutOnVendorSale = new("vendor-no-cut", "No auction-house cut applies to a vendor sale.");
    static readonly DealAssumption _vendorPrice = new("vendor-price", "The vendor price is the sell price your item catalog observed for this item.");
    static readonly DealAssumption _depthUnknown = new("depth-unknown", "Only the cheapest unit price is known. How many units are at this price is not observed.");
    static readonly DealAssumption _askIsNotSale = new("ask-not-sale", "The typical price is a median of asks seen in your scans, not of sales. A sale at that price is not guaranteed.");
    static readonly DealAssumption _grossGap = new("gross-gap", "This compares two asks before any fees. It does not estimate resale proceeds.");
    static readonly DealAssumption _reagentAsks = new("reagent-asks", "Each reagent is costed at its cheapest observed ask. Buying the required quantity can cost more.");
    static readonly DealAssumption _cooldown = new("cooldown", "This recipe has a cooldown, so it cannot be repeated freely.");
    static readonly DealAssumption _depositUnknown = new("deposit-unknown", "Deposit unknown: this is an after-cut upper bound, not net proceeds.");
    static readonly DealAssumption _feeScenario = new("fee-scenario", "Auction fees and deposit behavior are assumed, not verified on Forever.");

    internal static IEnumerable<MarketDeal> BelowVendor(DealInputs inputs) =>
        from quote in inputs.Quotes.Values
        // A synthetic ask is never compared with a real vendor price.
        where !quote.IsFixture && inputs.VendorFloors.TryGetValue(quote.ItemId, out var floor) && !floor.IsFixture
            && floor.TotalFor(1) is { } vendorCopper && quote.AskCopper < vendorCopper
        let vendor = inputs.VendorFloors[quote.ItemId]
        let label = inputs.Label(quote.ItemId)
        select new MarketDeal(
            DealKinds.BelowVendor, quote.ItemId, label.Name, label.Category, quote.AskCopper, vendor.UnitCopper, quote.AskCopper,
            vendor.UnitCopper - quote.AskCopper, null, quote.Evidence(), vendor.ObservedAt, null,
            [_noCutOnVendorSale, _vendorPrice, _depthUnknown]);

    internal static IEnumerable<MarketDeal> BelowTypical(DealInputs inputs, DealThresholds thresholds) =>
        from quote in inputs.Quotes.Values
        where HasTypical(quote, thresholds) && quote.AskCopper * 100m < quote.TypicalCopper!.Value * (decimal)thresholds.BelowTypicalPercent
        let typical = quote.TypicalCopper!.Value
        let label = inputs.Label(quote.ItemId)
        select new MarketDeal(
            DealKinds.BelowTypical, quote.ItemId, label.Name, label.Category, quote.AskCopper, typical, quote.AskCopper,
            typical - quote.AskCopper, Math.Round((double)quote.AskCopper / typical * 100, 1), quote.Evidence(), null, null,
            [_askIsNotSale, _grossGap, _depthUnknown]);

    /// <summary>Craft spreads need the recorded auction-house cut; without one the kind is not computed.</summary>
    internal static IEnumerable<MarketDeal> CraftSpread(DealInputs inputs, DealThresholds thresholds)
    {
        if (inputs.Fees is null && inputs.ListingFees is null)
        {
            yield break;
        }

        foreach (var recipe in inputs.Recipes.All)
        {
            if (!inputs.Quotes.TryGetValue(recipe.Output.ItemId, out var output) || !HasTypical(output, thresholds))
            {
                continue;
            }

            if (Reagents(recipe, inputs) is { } reagents && CraftDeal(recipe, output, reagents, inputs) is { } deal)
            {
                yield return deal;
            }
        }
    }

    static MarketDeal? CraftDeal(CatalogRecipe recipe, ScanQuote output, DealReagent[] reagents, DealInputs inputs)
    {
        var typical = output.TypicalCopper!.Value;
        var gross = (decimal)typical * recipe.Output.Quantity;
        var cost = reagents.Sum(reagent => (decimal)reagent.Quantity * reagent.UnitCopper);
        if (gross > VendorFloorQuote.MaxSafeCopper || cost > VendorFloorQuote.MaxSafeCopper)
        {
            return null;
        }

        var isFixture = !recipe.IsObserved || output.IsFixture || reagents.Any(reagent => reagent.IsFixture);
        var fees = inputs.ListingFees?.Invoke(recipe.Output.ItemId, recipe.Output.Quantity, isFixture) ?? inputs.Fees!;
        var total = (long)cost;
        // Stress case: one lost deposit before a sale. An unknown deposit leaves only an upper bound.
        var proceeds = AfterCut((long)gross, fees.CutBasisPoints) - (fees.DepositCopper ?? 0);
        if (proceeds <= total)
        {
            return null;
        }

        var evidence = output.Evidence() with
        {
            IsStale = output.IsStale || reagents.Any(reagent => reagent.IsStale),
            IsFixture = isFixture
        };
        var label = inputs.Label(recipe.Output.ItemId);
        return new(
            DealKinds.CraftSpread, recipe.Output.ItemId, label.Name, label.Category, null, proceeds, total, proceeds - total,
            null, evidence, null,
            new(recipe.RecipeId, recipe.Name, recipe.ProfessionKey, recipe.Output.Quantity, inputs.Recipes.KnownBy(recipe), reagents, typical),
            [
                _askIsNotSale, _reagentAsks, .. FeeAssumptions(fees),
                .. (recipe.CooldownGroup is null ? Array.Empty<DealAssumption>() : new[] { _cooldown })
            ]);
    }

    internal static long AfterCut(long gross, int cutBasisPoints) => AuctionFeeAssumptions.AfterCut(gross, cutBasisPoints);

    internal static int Rank(string confidence) => confidence switch
    {
        ConfidenceClasses.High => 3,
        ConfidenceClasses.Medium => 2,
        ConfidenceClasses.Low => 1,
        _ => 0
    };

    static bool HasTypical(ScanQuote quote, DealThresholds thresholds) =>
        quote.TypicalCopper is > 0 && quote.SampleCount >= thresholds.MinimumHistorySamples
        && Rank(quote.Confidence) >= Rank(thresholds.MinimumConfidence);

    static DealAssumption[] FeeAssumptions(SellFeeEvidence fees) =>
        [
            _feeScenario,
            new("cut-applied", string.Create(CultureInfo.InvariantCulture, $"Auction-house cut of {fees.CutBasisPoints / 100m:0.##}% subtracted."),
                fees.CutBasisPoints / 100m),
            fees.DepositCopper is { } deposit
                ? new("deposit-deducted", string.Create(CultureInfo.InvariantCulture, $"Subtracts one assumed lost deposit of {deposit}c before a sale."), deposit)
                : _depositUnknown
        ];

    // Direct purchase of one craft's whole reagents. Don't substitute synthetic vendor prices or fractional intermediate crafts.
    static DealReagent[]? Reagents(CatalogRecipe recipe, DealInputs inputs)
    {
        var rows = new List<DealReagent>();
        foreach (var reagent in recipe.Reagents.OrderBy(reagent => reagent.ItemId))
        {
            if (!inputs.Quotes.TryGetValue(reagent.ItemId, out var quote)
                || (quote.UnitsListed is { } available && available < reagent.Quantity))
            {
                return null;
            }

            rows.Add(new(
                reagent.ItemId, inputs.Label(reagent.ItemId).Name, reagent.Quantity, quote.AskCopper, quote.ObservedAt, quote.Source,
                quote.FactType, quote.IsStale, quote.IsFixture));
        }

        return [.. rows];
    }
}
