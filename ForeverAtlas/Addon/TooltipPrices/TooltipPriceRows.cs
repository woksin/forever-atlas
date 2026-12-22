// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json.Serialization;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Addon.TooltipPrices;

internal sealed record TooltipPriceRow(int ItemId, long Copper, long ObservedAt, string Source, int Scans, int Days, bool WarmingUp)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TooltipBestUse? BestUse { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Trend { get; init; }
}

internal sealed class TooltipPriceRows(IReadModels models, WorkspaceId workspace, MarketKey market)
{
    // The same per-section budget keeps the combined JSON and Lua below the Connector's 256 KiB limits.
    internal const int MaximumItems = 1000;
    const long MaximumExactInteger = 9007199254740991;

    internal async Task<TooltipPriceRow[]> Load(AccountSnapshot snapshot, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var watched = await models.Current<WatchlistEntry>(entry => entry.WorkspaceId == workspace && entry.MarketKey == market)
            .WaitAsync(cancellationToken);
        var tree = await models.GetInstanceById<GoalTree>(workspace.Value);
        var restock = await RestockItems(snapshot, cancellationToken);
        var goals = tree is { IsDeleted: false }
            ? tree.Goals.Where(goal => goal.Target.Measure == GoalMeasure.ItemsHeld).Select(goal => goal.Target.ItemId.GetValueOrDefault()).Order()
            : Enumerable.Empty<int>();
        var ids = watched.Select(entry => entry.ItemId).Order().Concat(goals).Concat(restock)
            .Concat(snapshot.Holdings.Where(IsHeld).Select(row => row.ItemId).Order())
            .Where(id => id > 0).Distinct().Take(MaximumItems).ToArray();
        if (ids.Length == 0) return [];

        // A shared market row can include scans imported by another workspace; never label those as the player's own.
        var scans = await ScansFor(ids, cancellationToken);
        var sources = scans.Select(price => (price.ItemId, Source: Latest(price, now)))
            .Where(row => row.Source is not null).ToDictionary(row => row.ItemId, row => row.Source!);
        var rows = sources.OrderBy(row => row.Key).Select(row => ToRow(row.Key, row.Value, now)).ToArray();
        var held = snapshot.AvailableTotals();
        var candidates = rows.Where(row => held.GetValueOrDefault(row.ItemId) > 0).Select(row => row.ItemId).ToHashSet();
        if (candidates.Count == 0) return rows;

        var recipes = await RecipesFor(snapshot, candidates, cancellationToken);
        await IncludeRecipeScans(sources, recipes, now, cancellationToken);
        var prices = new PriceBook(sources.ToDictionary(row => row.Key, row => Quote(row.Key, row.Value)), held);
        var vendor = await VendorFloorsFor(candidates, cancellationToken);
        var activeGoals = tree is { IsDeleted: false } ? tree.Goals : [];
        return WithBudget(rows, id => TooltipBestUse.Select(id, held.GetValueOrDefault(id), recipes[id], prices,
            vendor.GetValueOrDefault(id), activeGoals));
    }

    async Task<ILookup<int, CatalogRecipe>> RecipesFor(AccountSnapshot snapshot, HashSet<int> candidates, CancellationToken cancellationToken)
    {
        var state = await ProfessionState.Load(workspace, snapshot, models).WaitAsync(cancellationToken);
        return state.Catalog.Recipes.Where(recipe => recipe.IsObserved && recipe.HasKnownReagents &&
                recipe.Output is { ItemId: > 0, Quantity: > 0 })
            .SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Where(candidates.Contains).Distinct()
                .Select(id => (Id: id, Recipe: recipe)))
            .ToLookup(row => row.Id, row => row.Recipe);
    }

    async Task IncludeRecipeScans(Dictionary<int, AuctionSourceObservation> sources, ILookup<int, CatalogRecipe> recipes,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var related = recipes.SelectMany(group => group).Distinct()
            .SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Append(recipe.Output.ItemId))
            .Where(id => !sources.ContainsKey(id)).Distinct().ToArray();
        if (related.Length == 0) return;
        foreach (var scan in await ScansFor(related, cancellationToken))
            if (Latest(scan, now) is { } source) sources.TryAdd(scan.ItemId, source);
    }

    async Task<Dictionary<int, VendorFloorQuote>> VendorFloorsFor(HashSet<int> candidates, CancellationToken cancellationToken)
    {
        var floors = await models.Current<ItemInfo>(row => row.WorkspaceId == workspace && candidates.Contains(row.Observation.ItemId))
            .WaitAsync(cancellationToken);
        return floors.Where(row => row.Id == ItemInfoId.For(workspace, row.Observation.ItemId))
            .Select(ObservedVendorFloor.QuoteFor).OfType<VendorFloorQuote>().ToDictionary(quote => quote.ItemId);
    }

    static TooltipPriceRow[] WithBudget(TooltipPriceRow[] rows, Func<int, TooltipBestUse?> select)
    {
        // Compact price rows leave room for the trend table within the same wire budget (including CRLF).
        var priceBytes = rows.Sum(row => 144 + Digits(row.Scans) + Digits(row.Days));
        var remainingBytes = Math.Min(8 * 1024, 256 * 1024 - 6 * 1024 - 105 * MaximumItems - priceBytes);
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            if (select(row.ItemId) is not { } use) continue;
            var cost = 96 + 12 * (use.RecipeName?.Length ?? 0);
            if (cost > remainingBytes) continue;
            remainingBytes -= cost;
            rows[index] = row with { BestUse = use };
        }
        return rows;
    }

    Task<IReadOnlyList<WorkspaceItemScan>> ScansFor(int[] ids, CancellationToken cancellationToken) =>
        models.Current<WorkspaceItemScan>(row => row.WorkspaceId == workspace && row.MarketKey == market && ids.Contains(row.ItemId))
            .WaitAsync(cancellationToken);

    static ItemPriceQuote Quote(int itemId, AuctionSourceObservation source)
    {
        var reference = source.LatestReference();
        return new(itemId, source.MinAskCopper, reference is > 0 and <= MaximumExactInteger ? reference : null,
            source.Quantity, source.ObservedAt, source.ProviderId.Value, source.IsFixture);
    }

    static int Digits(int value) => value.ToString(CultureInfo.InvariantCulture).Length;

    static bool IsHeld(Holding holding) => holding.Quantity > 0 &&
        holding.Location is InventoryLocation.Bags or InventoryLocation.Bank or InventoryLocation.Equipped;

    async Task<IEnumerable<int>> RestockItems(AccountSnapshot snapshot, CancellationToken cancellationToken)
    {
        var templates = await RestockTemplateBook.Load(workspace, models);
        var active = snapshot.Characters.Select(character => character.Id).ToHashSet();
        var profiles = await models.Current<RestockProfile>(profile => profile.WorkspaceId == workspace).WaitAsync(cancellationToken);
        return EffectiveRestock.Apply(templates, snapshot.Characters, profiles.Where(profile => active.Contains(profile.CharacterId)))
            .SelectMany(profile => profile.Items).Select(item => item.ItemId).Order();
    }

    static AuctionSourceObservation? Latest(WorkspaceItemScan price, DateTimeOffset now) =>
        price.Sources.Where(scan => IsEligible(scan, now)).OrderByDescending(scan => scan.ObservedAt)
            .ThenBy(scan => scan.ProviderId.Value, StringComparer.Ordinal).FirstOrDefault();

    static TooltipPriceRow ToRow(int itemId, AuctionSourceObservation source, DateTimeOffset now)
    {
        var depth = source.HistoryDepth();
        var ask = source.MinAskCopper!.Value;
        return new(itemId, ask, source.ObservedAt.ToUnixTimeSeconds(), "own-scan", depth.Scans, depth.Days, depth.IsWarmingUp)
        {
            Trend = TrendAgainstRecentAsks(source, ask, now)
        };
    }

    static int? TrendAgainstRecentAsks(AuctionSourceObservation source, long ask, DateTimeOffset now)
    {
        // The workspace source window already holds the same-market history. A missing median marker denotes undated
        // or unpriced evidence; compare minimum asks, not the snapshot median used by the app's separate reference.
        var from = now - ItemPrice.Horizon;
        var points = (source.Window ?? []).Where(point => point.ObservedAt >= from && point.ObservedAt <= now &&
            !point.IsInferred && point.AskCopper is > 0 && point.MedianCopper is > 0).ToArray();
        if (points.DistinctBy(point => point.ObservedAt.UtcDateTime.Date).Take(3).Count() < 3) return null;

        var asks = points.Select(point => point.AskCopper!.Value).Order().ToArray();
        // Compare against twice the median to keep half-copper medians and the inclusive 5% band exact.
        var twiceMedian = (Int128)asks[(asks.Length - 1) / 2] + asks[asks.Length / 2];
        var scaledAsk = (Int128)ask * 200;
        return scaledAsk < twiceMedian * 95 ? -1 : scaledAsk > twiceMedian * 105 ? 1 : 0;
    }

    static bool IsEligible(AuctionSourceObservation scan, DateTimeOffset now) =>
        scan.FactType == FactTypes.Observed && !scan.IsFixture && OwnScanSources.Includes(scan.ProviderId, false, false) &&
        scan.ObservedAt <= now && scan.ObservedAt.ToUnixTimeSeconds() > 0 &&
        scan.MinAskCopper is > 0 and <= MaximumExactInteger && scan.Quantity is null or > 0;
}
