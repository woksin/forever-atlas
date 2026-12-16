// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Addon.TooltipPrices;

internal sealed record TooltipPriceRow(int ItemId, long Copper, long ObservedAt, string Source, int Scans, int Days, bool WarmingUp);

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
        var prices = await models.Current<WorkspaceItemScan>(row => row.WorkspaceId == workspace && row.MarketKey == market && ids.Contains(row.ItemId))
            .WaitAsync(cancellationToken);
        return [.. prices.Select(price => Latest(price, now)).OfType<TooltipPriceRow>().OrderBy(row => row.ItemId)];
    }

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

    static TooltipPriceRow? Latest(WorkspaceItemScan price, DateTimeOffset now)
    {
        var source = price.Sources.Where(scan => IsEligible(scan, now)).OrderByDescending(scan => scan.ObservedAt)
            .ThenBy(scan => scan.ProviderId.Value, StringComparer.Ordinal).FirstOrDefault();
        if (source?.MinAskCopper is not { } copper) return null;

        var depth = source.HistoryDepth();
        return new(price.ItemId, copper, source.ObservedAt.ToUnixTimeSeconds(), "own-scan", depth.Scans, depth.Days, depth.IsWarmingUp);
    }

    static bool IsEligible(AuctionSourceObservation scan, DateTimeOffset now) =>
        scan.FactType == FactTypes.Observed && !scan.IsFixture && OwnScanSources.Includes(scan.ProviderId, false, false) &&
        scan.ObservedAt <= now && scan.ObservedAt.ToUnixTimeSeconds() > 0 &&
        scan.MinAskCopper is > 0 and <= MaximumExactInteger && scan.Quantity is null or > 0;
}
