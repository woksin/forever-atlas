using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.Assumptions;

internal sealed class AuctionFeeEstimates(SellPreferences preferences, DateTimeOffset asOf,
    IReadOnlyDictionary<(string Market, int Item, int Units), AuctionMailOutcome> invoices,
    IReadOnlyDictionary<int, long> vendorValues)
{
    internal static async Task<AuctionFeeEstimates> Load(WorkspaceId workspace, SellPreferences preferences, IReadModels models,
        DateTimeOffset asOf, IEnumerable<ItemInfo>? catalog = null)
    {
        var invoices = await LoadInvoices(workspace, models, asOf);
        var items = catalog ?? await models.Current<ItemInfo>(row => row.WorkspaceId == workspace);
        var vendorValues = items.Where(row => row.Observation.ObservedAt <= asOf && row.Observation.VendorSellCopper is >= 0)
            .ToDictionary(row => row.Observation.ItemId, row => row.Observation.VendorSellCopper!.Value);
        return new(preferences, asOf, invoices, vendorValues);
    }

    static async Task<Dictionary<(string Market, int Item, int Units), AuctionMailOutcome>> LoadInvoices(
        WorkspaceId workspace, IReadModels models, DateTimeOffset asOf)
    {
        var roster = await LinkedObservations.Current(workspace, models);
        var markets = roster.Where(character => !character.IsDemo).ToDictionary(character => character.Id, MarketOf);
        var since = asOf.AddDays(-30);
        var sales = await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == workspace && !row.IsSample && !row.IsPending &&
            row.Kind == AuctionMailKind.Sale && row.ObservedAt >= since && row.ObservedAt <= asOf);
        return sales.Where(row => HasDepositEvidence(row) && markets.GetValueOrDefault(row.CharacterId) is not null)
            .OrderByDescending(row => row.ObservedAt).ThenBy(row => row.Id.Value)
            .GroupBy(row => (markets[row.CharacterId]!, row.ItemId!.Value, row.Quantity!.Value))
            .ToDictionary(group => group.Key, group => group.First());
    }

    static bool HasDepositEvidence(AuctionMailOutcome row) => row is
        { ItemId.Value: > 0, Quantity: > 0, DepositCopper: >= 0 and <= VendorFloorQuote.MaxSafeCopper };

    internal int CutFor(string market) => RecordedFor(market)?.CutBasisPoints ?? Model.CutBasisPoints;

    internal SellFeeEvidence For(string market, int item, long units, long? vendorUnitCopper = null, bool fixture = false)
    {
        var recorded = RecordedFor(market);
        var invoice = fixture ? null : InvoiceFor(market, item, units);
        var vendor = vendorUnitCopper ?? (fixture ? null : VendorFor(market, item));
        return new(market, recorded?.CutBasisPoints ?? Model.CutBasisPoints,
            invoice?.DepositCopper ?? recorded?.DepositCopper ?? Model.DepositFor(units, vendor),
            recorded?.Source ?? "workspace-assumptions", recorded?.RecordedAt ?? asOf);
    }

    AuctionMailOutcome? InvoiceFor(string market, int item, long units) => units is > 0 and <= int.MaxValue
        ? invoices.GetValueOrDefault((market, item, (int)units)) : null;

    long? VendorFor(string market, int item) =>
        preferences.VendorPrices.FirstOrDefault(row => row.Market?.Value == market && row.ItemId?.Value == item && row.RecordedAt <= asOf)?.UnitCopper
        ?? (vendorValues.TryGetValue(item, out var copper) ? copper : null);

    AuctionFeeAssumptions Model => preferences.AuctionAssumptions ?? AuctionFeeAssumptions.Default;

    SellFeeEvidence? RecordedFor(string market) => preferences.Fees.FirstOrDefault(fee => fee.Market == market && fee.RecordedAt <= asOf &&
        fee.CutBasisPoints is >= 0 and <= AuctionFeeAssumptions.BasisPointScale);

    internal static string? MarketOf(CharacterDetail character) =>
        character.Faction is { } faction && Known(faction) && Known(character.Region.Value) && Known(character.Ruleset.Value)
            ? MarketKey.For(character.Region.Value, character.Ruleset.Value, faction).Value : null;

    static bool Known(string part) => !string.IsNullOrWhiteSpace(part) && !part.Trim().Equals("Unknown", StringComparison.OrdinalIgnoreCase);
}
