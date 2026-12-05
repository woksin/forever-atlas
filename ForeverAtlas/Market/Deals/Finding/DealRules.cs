using System.Globalization;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Prices;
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
    Func<int, (string Name, string Category)> Label,
    bool DemoWorkspace);

internal static class DealRules
{
    internal const string NoCutOnVendorSale = "No auction-house cut applies to a vendor sale.";
    internal const string OneListingKnown = "Only the cheapest listing is known. How many units are at this price is not observed.";
    internal const string AskIsNotSale = "The typical price is a median of asks seen in your scans, not of sales. A sale at that price is not guaranteed.";
    internal const string ReagentAsks = "Each reagent is costed at its cheapest observed ask. Buying more than one listing can cost more.";

    internal static IEnumerable<MarketDeal> BelowVendor(DealInputs inputs) =>
        from quote in inputs.Quotes.Values
        // A synthetic ask is never compared with a real vendor price.
        where !quote.IsFixture && inputs.VendorFloors.TryGetValue(quote.ItemId, out var floor) && !floor.IsFixture && quote.AskCopper < floor.UnitCopper
        let vendor = inputs.VendorFloors[quote.ItemId]
        let label = inputs.Label(quote.ItemId)
        select new MarketDeal(
            DealKinds.BelowVendor, quote.ItemId, label.Name, label.Category, quote.AskCopper, vendor.UnitCopper, quote.AskCopper,
            vendor.UnitCopper - quote.AskCopper, null, quote.Evidence(), vendor.ObservedAt, null,
            [NoCutOnVendorSale, "The vendor price is the sell price your item catalog observed for this item.", OneListingKnown]);

    internal static IEnumerable<MarketDeal> BelowTypical(DealInputs inputs, DealThresholds thresholds) =>
        from quote in inputs.Quotes.Values
        where HasTypical(quote, thresholds) && quote.AskCopper * 100m < quote.TypicalCopper!.Value * (decimal)thresholds.BelowTypicalPercent
        let typical = quote.TypicalCopper!.Value
        let label = inputs.Label(quote.ItemId)
        let resale = inputs.Fees is { } fees ? AfterCut(typical, fees.CutBasisPoints) : typical
        select new MarketDeal(
            DealKinds.BelowTypical, quote.ItemId, label.Name, label.Category, quote.AskCopper, typical, quote.AskCopper,
            resale - quote.AskCopper, Math.Round((double)quote.AskCopper / typical * 100, 1), quote.Evidence(), null, null,
            [AskIsNotSale, .. FeeAssumptions(inputs.Fees), OneListingKnown]);

    /// <summary>Craft spreads need the recorded auction-house cut; without one the kind is not computed.</summary>
    internal static IEnumerable<MarketDeal> CraftSpread(DealInputs inputs, DealThresholds thresholds)
    {
        if (inputs.Fees is not { } fees)
        {
            yield break;
        }

        var book = new PriceBook(
            inputs.Quotes.Values.ToDictionary(quote => quote.ItemId, quote => new ItemPriceQuote(
                quote.ItemId, quote.AskCopper, null, quote.UnitsListed, quote.ObservedAt, quote.Source, quote.IsFixture)),
            new Dictionary<int, long>());
        var costing = new CraftCosting(book, inputs.Recipes);
        foreach (var recipe in inputs.Recipes.All.Where(recipe => recipe.Output is { ItemId: > 0, Quantity: > 0 }))
        {
            if (!inputs.Quotes.TryGetValue(recipe.Output.ItemId, out var output) || !HasTypical(output, thresholds)
                || costing.CostOf(recipe) is not { } cost || Reagents(recipe, costing, inputs) is not { } reagents)
            {
                continue;
            }

            var typical = output.TypicalCopper!.Value;
            var gross = (decimal)typical * recipe.Output.Quantity;
            if (gross > VendorFloorQuote.MaxSafeCopper || cost > VendorFloorQuote.MaxSafeCopper)
            {
                continue;
            }

            var total = (long)decimal.Ceiling(cost);
            var proceeds = AfterCut((long)gross, fees.CutBasisPoints);
            if (proceeds <= total)
            {
                continue;
            }

            var oldest = reagents.Select(reagent => reagent.ObservedAt).OfType<DateTimeOffset>().Append(output.ObservedAt).Min();
            var evidence = output.Evidence() with
            {
                ObservedAt = oldest,
                IsStale = output.IsStale || reagents.Any(reagent => reagent.IsStale),
                IsFixture = output.IsFixture || reagents.Any(reagent => reagent.IsFixture)
            };
            var label = inputs.Label(recipe.Output.ItemId);
            yield return new(
                DealKinds.CraftSpread, recipe.Output.ItemId, label.Name, label.Category, null, proceeds, total, proceeds - total,
                null, evidence, null,
                new(recipe.Name, recipe.ProfessionKey, recipe.Output.Quantity, inputs.Recipes.KnownBy(recipe), reagents, typical),
                [
                    AskIsNotSale, ReagentAsks, .. FeeAssumptions(fees),
                    "The scan time shown is the oldest observation among the output and the reagents.",
                    .. (string[])(recipe.CooldownGroup is null ? [] : ["This recipe has a cooldown, so it cannot be repeated freely."])
                ]);
        }
    }

    internal static long AfterCut(long gross, int cutBasisPoints) => (long)decimal.Floor(gross * (10_000m - cutBasisPoints) / 10_000m);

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

    static string[] FeeAssumptions(SellFeeEvidence? fees) => fees is null
        ? ["No auction-house cut is recorded for this market, so none is subtracted. Record it under Sell or keep to see profit after the cut."]
        :
        [
            string.Create(CultureInfo.InvariantCulture, $"Auction-house cut of {fees.CutBasisPoints / 100m:0.##}% subtracted, as you recorded it ({fees.Source})."),
            fees.DepositCopper is { } deposit
                ? string.Create(CultureInfo.InvariantCulture, $"Deposit of {deposit}c per listing, as you recorded it, is not subtracted. It is lost when a listing does not sell.")
                : "No deposit is recorded, so none is considered. It is lost when a listing does not sell."
        ];

    // The raw materials behind one craft. Null when a material has no observed ask, so the cost is not a scan fact.
    static DealReagent[]? Reagents(CatalogRecipe recipe, CraftCosting costing, DealInputs inputs)
    {
        var materials = new Dictionary<int, decimal>();
        foreach (var reagent in recipe.Reagents)
        {
            costing.AddRawMaterials(reagent.ItemId, reagent.Quantity, materials);
        }

        var rows = new List<DealReagent>();
        foreach (var (itemId, quantity) in materials.OrderBy(material => material.Key))
        {
            var price = costing.Prices.Acquisition(itemId);
            var fromScan = price.Basis == PriceBasis.Auction && inputs.Quotes.ContainsKey(itemId);
            // A demo workspace may also use the synthetic vendor prices of the fixture catalog; they are marked as fixture.
            if (price.Copper is not { } copper || (!fromScan && !inputs.DemoWorkspace))
            {
                return null;
            }

            var quote = fromScan ? inputs.Quotes[itemId] : null;
            rows.Add(new(
                itemId, inputs.Label(itemId).Name, quantity, copper, quote?.ObservedAt, quote?.Source ?? "synthetic vendor price",
                quote?.IsStale ?? false, quote?.IsFixture ?? true));
        }

        return [.. rows];
    }
}
