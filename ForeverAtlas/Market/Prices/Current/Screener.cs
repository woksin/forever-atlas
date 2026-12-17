using System.Globalization;
using System.Reactive.Linq;
using Cratis.Arc.Queries;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>Scalar market evidence for list screens. Individual price windows are not part of this view.</summary>
[ReadModel]
public record ScreenerPrice(
    MarketKey MarketKey, int ItemId, string ItemName, string Category, long? AskCopper, long? ReferenceCopper,
    long? DepthNearAskQuantity, int? Listings, long? SpreadCopper, double? Change24hPercent, double? Change7dPercent,
    double? VolatilityPercent, string Confidence, DateTimeOffset ObservedAt, ProviderId ProviderId, string FactType,
    bool IsFixture, PriceHistoryDepth ReferenceHistoryDepth, PriceHistoryDepth AskHistoryDepth,
    ScreenerAsk? LowAsk, ScreenerAsk? HighAsk, ScreenerAsk? LatestAsk)
{
    public bool UsesCatalogName { get; init; }
    public int? CatalogQuality { get; init; }
    public bool PageHasNext { get; init; }

    /// <summary>How far the ask is under the reference, in percent of the reference. Absent without a listed ask or a settled reference.</summary>
    public double? DiscountPercent => AskCopper is > 0 && ReferenceCopper is > 0
        ? (double)(ReferenceCopper.Value - AskCopper.Value) / ReferenceCopper.Value * 100 : null;

    public static ISubject<IEnumerable<ScreenerPrice>> ScreenerPricesInWorkspace(
        WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, ScreenerPriceView view,
        int? offset = null, int? limit = null, string? category = null,
        string? term = null, bool? onlyListed = null, double? staleHours = null, bool? useCatalogNames = null, string? locale = null, double? minDiscountPercent = null,
        TimeProvider? clock = null, IQueryContextManager? context = null,
        double? minSellThroughPercent = null, bool? ownCraftOutputsOnly = null)
    {
        var sorting = context?.Current?.Sorting ?? Sorting.None;
        var time = clock ?? TimeProvider.System;
        var selling = new ScreenerSellingFilter(minSellThroughPercent, ownCraftOutputsOnly == true);
        return models.Observe<Workspace>(workspace => workspace.Id == workspaceId)
            .Select(rows => rows.SingleOrDefault()?.IsDemo).DistinctUntilChanged()
            .Select(demo =>
            {
                if (demo is null) return Observable.Return(Enumerable.Empty<ScreenerPrice>());
                var prices = selling.Apply(view.Observe(marketKey, models)
                    .Select(rows => demo.Value ? rows : rows.Where(price => !price.IsFixture)), workspaceId, models, time);
                if (limit is not { } size) return prices;

                var watched = category == "watchlist"
                    ? models.Observe<WatchlistEntry>(entry => entry.WorkspaceId == workspaceId && entry.MarketKey == marketKey)
                        .Select(rows => rows.Select(row => row.ItemId).ToHashSet())
                    : Observable.Return(new HashSet<int>());
                var names = useCatalogNames == true && !demo.Value
                    ? models.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId)
                        .Select(rows => rows.GroupBy(row => row.Observation.ItemId)
                            .ToDictionary(group => group.Key, group => group.MaxBy(row => row.Observation.ObservedAt)!.Observation))
                    : Observable.Return(new Dictionary<int, ItemInfoObservation>());
                var search = (term ?? string.Empty).Trim();
                if (search.Length > 128) search = search[..128];
                var page = new ScreenerPage(Math.Max(offset ?? 0, 0), Math.Clamp(size, 1, 200), sorting,
                    category, search, onlyListed == true, staleHours, locale is "nb" or "nb-NO", time,
                    minDiscountPercent is { } minimum && double.IsFinite(minimum) ? minimum : null);
                return prices.CombineLatest(watched, names, (rows, watchlist, catalog) => page.Read(rows, watchlist, catalog));
            })
            .Switch().AsLiveQuery();
    }

    internal static ScreenerPrice From(ItemPrice price)
    {
        var reference = price.HistoryDepth();
        PricePoint? low = null, high = null, latest = null;
        var asks = new List<DateTimeOffset>();
        foreach (var point in price.Window ?? [])
        {
            if (point.AskCopper is not > 0) continue;
            if (latest is null || point.ObservedAt > latest.ObservedAt) latest = point;
            if (point.IsInferred) continue;
            asks.Add(point.ObservedAt);
            if (low is null || point.AskCopper < low.AskCopper || point.AskCopper == low.AskCopper && point.ObservedAt > low.ObservedAt) low = point;
            if (high is null || point.AskCopper > high.AskCopper || point.AskCopper == high.AskCopper && point.ObservedAt > high.ObservedAt) high = point;
        }
        var askDepth = price.FactType == FactTypes.Inferred ? PriceHistoryDepth.Empty : PriceHistoryDepth.From(asks);
        return new(price.MarketKey, price.ItemId, price.ItemName, price.Category, price.AskCopper,
            reference.IsWarmingUp ? null : price.ReferenceCopper, price.DepthNearAskQuantity, price.Listings, price.SpreadCopper,
            price.Change24hPercent, price.Change7dPercent, price.VolatilityPercent, price.Confidence, price.ObservedAt,
            price.ProviderId, price.FactType, price.IsFixture, reference, askDepth, Ask(low), Ask(high), Ask(latest));
    }

    static ScreenerAsk? Ask(PricePoint? point) => point?.AskCopper is { } copper ? new(copper, point.ObservedAt) : null;
}

public record ScreenerAsk(long Copper, DateTimeOffset ObservedAt);

internal sealed record ScreenerSellingFilter(double? MinimumPercent, bool OwnCraftOutputsOnly)
{
    const int MinimumOutcomes = 5;
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    internal IObservable<IEnumerable<ScreenerPrice>> Apply(
        IObservable<IEnumerable<ScreenerPrice>> prices, WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        MinimumPercent is null && !OwnCraftOutputsOnly ? prices : prices.CombineLatest(Observe(workspaceId, models, clock),
            (rows, matching) => rows.Where(price => matching.Contains(price.ItemId)));

    IObservable<IReadOnlySet<int>> Observe(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        var recipes = OwnCraftOutputsOnly
            ? models.Observe<KnownRecipeObservation>(recipe => recipe.WorkspaceId == workspaceId)
            : Observable.Return(Enumerable.Empty<KnownRecipeObservation>());
        return Observable.CombineLatest(AuctionOutcomeHistory.Evidence(workspaceId, models), recipes,
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery), (evidence, known, _) => MatchingItems(evidence, known, clock.GetUtcNow()))
            .Scan((previous, current) => previous.SetEquals(current) ? previous : current)
            .DistinctUntilChanged();
    }

    internal IReadOnlySet<int> MatchingItems(AuctionOutcomeHistory.OutcomeEvidence evidence, IEnumerable<KnownRecipeObservation> known, DateTimeOffset now)
    {
        if (evidence.Workspace is not { IsDeleted: false, IsDemo: false } workspace) return new HashSet<int>();
        var outputs = OwnCraftOutputsOnly ? CraftOutputs(workspace, known) : null;
        var history = AuctionOutcomeHistory.Summarize(evidence, new(null, null), now.AddDays(-AuctionOutcomeHistory.Days), now);
        return history.Rows.Where(row => Matches(row, outputs)).Select(row => row.ItemId).OfType<int>().ToHashSet();
    }

    bool Matches(ObservedItemOutcomes row, IReadOnlySet<int>? outputs) =>
        row.ItemId is { } id and > 0 &&
        (MinimumPercent is not { } minimum || row.SampleSize >= MinimumOutcomes && (double)(row.SellThrough * 100) >= minimum) &&
        (outputs is null || row.SellThrough > 0 && outputs.Contains(id));

    static IReadOnlySet<int> CraftOutputs(WorkspaceContents workspace, IEnumerable<KnownRecipeObservation> known)
    {
        var members = workspace.CharacterIds.ToHashSet();
        return ObservedRecipeCatalog.Union(known.Where(recipe => recipe.WorkspaceId == workspace.Id && members.Contains(recipe.CharacterId.Value)))
            .Select(recipe => recipe.Latest.Recipe.OutputItemId).OfType<int>().Where(id => id > 0).ToHashSet();
    }
}

// Look one row ahead to signal another page without changing the existing collection response.
internal sealed record ScreenerPage(int Offset, int Limit, Sorting Sorting, string? Category,
    string Term, bool OnlyListed, double? StaleHours, bool IsNorwegian, TimeProvider Clock, double? MinDiscountPercent = null)
{
    bool Descending => Sorting.Direction == SortDirection.Descending;

    public IEnumerable<ScreenerPrice> Read(IEnumerable<ScreenerPrice> rows, IReadOnlySet<int> watched, IReadOnlyDictionary<int, ItemInfoObservation> names)
    {
        var cutoff = StaleHours is { } hours && double.IsFinite(hours)
            ? Clock.GetUtcNow().AddHours(-Math.Clamp(Math.Truncate(hours), 0, 2 * StalenessLimits.MarketStale.TotalHours)) : DateTimeOffset.MinValue;
        var matches = rows.Where(price => MatchesCategory(price, watched) && (!OnlyListed || price.AskCopper is not null) && price.ObservedAt >= cutoff &&
                (MinDiscountPercent is not { } minimum || price.DiscountPercent >= minimum))
            .Select(price => WithCatalogName(price, names))
            .Where(price => Term.Length == 0 || price.ItemName.Contains(Term, StringComparison.OrdinalIgnoreCase) ||
                Term == price.ItemId.ToString(CultureInfo.InvariantCulture));
        var nameOrder = StringComparer.Create(CultureInfo.GetCultureInfo(IsNorwegian ? "nb-NO" : "en-US"), ignoreCase: true);
        var ordered = Sorting.Field.Value switch
        {
            nameof(ScreenerPrice.AskCopper) => Sort(matches, price => price.AskCopper),
            nameof(ScreenerPrice.ReferenceCopper) => Sort(matches, price => price.ReferenceCopper),
            nameof(ScreenerPrice.DepthNearAskQuantity) => Sort(matches, price => price.DepthNearAskQuantity),
            nameof(ScreenerPrice.Listings) => Sort(matches, price => price.Listings),
            nameof(ScreenerPrice.SpreadCopper) => Sort(matches, price => price.SpreadCopper),
            nameof(ScreenerPrice.Change24hPercent) => Sort(matches, price => price.Change24hPercent),
            nameof(ScreenerPrice.Change7dPercent) => Sort(matches, price => price.Change7dPercent),
            nameof(ScreenerPrice.DiscountPercent) => Sort(matches, price => price.DiscountPercent),
            nameof(ScreenerPrice.VolatilityPercent) => Sort(matches, price => price.VolatilityPercent),
            nameof(ScreenerPrice.ObservedAt) => Descending ? matches.OrderByDescending(price => price.ObservedAt) : matches.OrderBy(price => price.ObservedAt),
            _ => Descending ? matches.OrderByDescending(price => price.ItemName, nameOrder) : matches.OrderBy(price => price.ItemName, nameOrder)
        };
        var page = ordered.ThenBy(price => price.ItemName, nameOrder).ThenBy(price => price.ItemId).Skip(Offset).Take(Limit + 1).ToArray();
        if (page.Length <= Limit) return page;
        page[0] = page[0] with { PageHasNext = true };
        return page[..Limit];
    }

    bool MatchesCategory(ScreenerPrice price, IReadOnlySet<int> watched) => Category switch
    {
        null or "all" => true,
        "watchlist" => watched.Contains(price.ItemId),
        _ => price.Category == Category
    };

    static ScreenerPrice WithCatalogName(ScreenerPrice price, IReadOnlyDictionary<int, ItemInfoObservation> names)
    {
        if (price.IsFixture || !IsIdLabel(price)) return price;
        var item = names.GetValueOrDefault(price.ItemId);
        return price with { ItemName = item?.Name ?? $"Item #{price.ItemId}", CatalogQuality = item?.Quality, UsesCatalogName = true };
    }

    static bool IsIdLabel(ScreenerPrice price) => string.IsNullOrEmpty(price.ItemName) ||
        string.Equals(price.ItemName, $"Item #{price.ItemId}", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(price.ItemName, $"Item {price.ItemId}", StringComparison.OrdinalIgnoreCase);

    IOrderedEnumerable<ScreenerPrice> Sort<T>(IEnumerable<ScreenerPrice> prices, Func<ScreenerPrice, T?> value) where T : struct
    {
        var knownFirst = prices.OrderBy(price => !value(price).HasValue);
        return Descending ? knownFirst.ThenByDescending(value) : knownFirst.ThenBy(value);
    }
}
