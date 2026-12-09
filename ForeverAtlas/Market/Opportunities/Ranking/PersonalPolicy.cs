using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Market.Portfolio.Positions;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Today.Preferences.Setting;

namespace ForeverAtlas.Market.Opportunities.Ranking;

internal sealed record PersonalPolicy(long? ProgressionCopper, RiskLimits Limits, SellPreferences Selling,
    DealPreferences Deals, IReadOnlyDictionary<int, WorkspaceItemScan> Scans, IReadOnlySet<int> OpenPositions)
{
    internal AuctionFeeEstimates? FeeEstimates { get; init; }

    internal static async Task<PersonalPolicy> Read(PlayerContext player, IReadModels models)
    {
        var workspace = player.Workspace;
        var market = player.Market;
        var planning = await models.GetInstanceById<PlanningPreferences>(workspace.Value);
        var scans = await models.Current<WorkspaceItemScan>(row => row.WorkspaceId == workspace && row.MarketKey == market);
        var positions = await models.Current<Position>(row => row.WorkspaceId == workspace && row.MarketKey == market);
        var selling = await SellPreferences.Load(workspace, models);
        return new(await ProgressionProtection.Read(workspace, player.IsDemo, player.AsOf, models), new(GoldFloorCopper: planning?.ReserveCopper?.Value),
            selling, await DealPreferences.Load(workspace, models),
            scans.ToDictionary(row => row.ItemId), positions.Where(row => row.Quantity > 0).Select(row => row.ItemId).ToHashSet())
        {
            FeeEstimates = player.IsDemo ? null : await AuctionFeeEstimates.Load(workspace, selling, models, player.AsOf)
        };
    }

    internal bool? Confidence(int? item, PersonalStrategy strategy, BookEvidence evidence, DateTimeOffset now)
    {
        if (item is not { } id) return null;
        var sell = strategy == PersonalStrategy.SellOwned;
        if (!sell && Deals.ExcludedItemIds.Contains(id)) return false;
        // Match the exact observed source and time; a newer scan must not certify a different book.
        var sources = Scans.GetValueOrDefault(id)?.Sources.Where(source => !source.IsFixture && source.FactType == FactTypes.Observed &&
            source.ProviderId == evidence.Source && source.ObservedAt == evidence.ObservedAt && source.RetrievedAt == evidence.RetrievedAt).ToArray();
        var maxAge = TimeSpan.FromHours(sell ? Selling.Threshold.MaxAgeHours : Deals.Thresholds.MaxScanAgeHours);
        var quote = ScanQuote.From(id, sources, null, false, now, maxAge);
        if (quote is null) return null;
        var minimum = sell ? Selling.Threshold.MinimumConfidence : Deals.Thresholds.MinimumConfidence;
        return !quote.IsStale && DealRules.Rank(quote.Confidence) >= DealRules.Rank(minimum) &&
            (sell || quote.SampleCount >= Deals.Thresholds.MinimumHistorySamples);
    }
}
