using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Deals.Finding;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Prices.CrossMarket;

/// <summary>One reference series per market, never a pooled price across houses or rulesets.</summary>
[ReadModel]
public record MarketReference(
    MarketKey MarketKey, ProviderId ProviderId, string FactType, bool IsFixture, DateTimeOffset ObservedAt,
    long? ReferenceCopper, PriceHistoryDepth HistoryDepth, bool CanRedistribute, bool CanDiscloseToAi, NeutralMarketHint[] Hints)
{
    public static ISubject<IEnumerable<MarketReference>> MarketReferencesForItem(WorkspaceId workspaceId, ItemKey itemId, IReadModels models, TimeProvider clock)
    {
        var itemNumber = itemId?.Value ?? 0;
        var alliance = FixtureMarketProvider.AllianceMarketKey;
        var horde = FixtureMarketProvider.HordeMarketKey;
        var fixtures = models.Observe<ItemSourceObservations>(row => row.ItemId == itemNumber && (row.MarketKey == alliance || row.MarketKey == horde));
        var scans = models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == workspaceId && row.ItemId == itemNumber);
        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() switch
            {
                { IsDeleted: false, IsDemo: true } => fixtures.Select(rows => References(rows.Select(row => (row.MarketKey, row.Sources)), true)),
                { IsDeleted: false } => Observable.CombineLatest(scans, SellPreferences.SellPreferencesForWorkspace(workspaceId, models),
                    Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)), (rows, preferences, _) =>
                        WithHints(References(rows.Select(row => (row.MarketKey, row.Sources)), false), preferences.SingleOrDefault(), clock.GetUtcNow())),
                _ => Observable.Return(Enumerable.Empty<MarketReference>())
            }).Switch().AsLiveQuery();
    }

    static IEnumerable<MarketReference> References(IEnumerable<(MarketKey Market, AuctionSourceObservation[] Sources)> markets, bool demo)
    {
        var references = markets.OrderBy(row => row.Market.Value, StringComparer.Ordinal).SelectMany(row => row.Sources
            .Where(source => source.IsFixture == demo && (!demo || source.ProviderId.Value == FixtureMarketProvider.Id) && CanShow(source))
            .Select(source => ToReference(row.Market, source))
            .OrderByDescending(reference => reference.ReferenceCopper.HasValue).ThenByDescending(reference => reference.ObservedAt)
            .ThenBy(reference => reference.ProviderId.Value, StringComparer.Ordinal).Take(1)).ToArray();
        return references.Length > 1 ? references : [];
    }

    static bool CanShow(AuctionSourceObservation source) =>
        SourceRights.CanPersist(source.ProviderId, SourceCapabilities.ItemSummary) &&
        SourceRights.CanPersist(source.ProviderId, SourceCapabilities.ObservedAt) &&
        SourceRights.CanPersist(source.ProviderId, SourceCapabilities.DerivedPersistence);

    static MarketReference ToReference(MarketKey market, AuctionSourceObservation source) => new(
        market, source.ProviderId, source.FactType, source.IsFixture, source.ObservedAt,
        source.FactType != FactTypes.Inferred ? source.LatestReference() : null, source.HistoryDepth(),
        SourceRights.CanExport(source.ProviderId, SourceCapabilities.ItemSummary),
        SourceRights.CanShowToAi(source.ProviderId, SourceCapabilities.ItemSummary), []);

    static IEnumerable<MarketReference> WithHints(IEnumerable<MarketReference> rows, SellPreferences? preferences, DateTimeOffset now)
    {
        if (preferences is null || preferences.Fees.Length == 0) return rows;
        var references = rows.ToArray();
        var maxAge = TimeSpan.FromHours(preferences.Threshold.MaxAgeHours);
        var eligible = references.Where(row => row.ReferenceCopper is > 0 and <= VendorFloorQuote.MaxSafeCopper &&
            row.ObservedAt <= now && now - row.ObservedAt <= maxAge).ToArray();
        return references.Select(buy => buy with
        {
            Hints = eligible.Contains(buy)
                ? [.. eligible.Where(sell => IsNeutralLink(buy.MarketKey, sell.MarketKey))
                    .Select(sell => Hint(buy, sell, preferences.Fees)).OfType<NeutralMarketHint>()]
                : []
        });
    }

    static bool IsNeutralLink(MarketKey buy, MarketKey sell) =>
        buy.Value.Split('/') is [var buyRegion, var buyRuleset, var buyHouse] &&
        sell.Value.Split('/') is [var sellRegion, var sellRuleset, var sellHouse] &&
        SameKnownPart(buyRegion, sellRegion) && SameKnownPart(buyRuleset, sellRuleset) &&
        ((buyHouse == "neutral" && IsFactionHouse(sellHouse)) || (sellHouse == "neutral" && IsFactionHouse(buyHouse)));

    static bool SameKnownPart(string left, string right) => left == right && left is not ("" or "unknown");

    static bool IsFactionHouse(string house) => house is "alliance" or "horde";

    static NeutralMarketHint? Hint(MarketReference buy, MarketReference sell, SellFeeEvidence[] fees)
    {
        var fee = fees.FirstOrDefault(row => row.Market == sell.MarketKey.Value && row.CutBasisPoints is >= 0 and <= 10_000);
        if (fee is null) return null;
        var gap = DealRules.AfterCut(sell.ReferenceCopper!.Value, fee.CutBasisPoints) - buy.ReferenceCopper!.Value;
        return gap > 0 ? new(sell.MarketKey, gap, fee.CutBasisPoints, fee.DepositCopper, fee.Source) : null;
    }
}

public record NeutralMarketHint(MarketKey Destination, long SpreadAfterCutCopper, int CutBasisPoints, long? DepositCopper, string FeeSource);
