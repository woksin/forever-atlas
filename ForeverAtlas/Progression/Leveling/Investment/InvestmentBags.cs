using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Progression.Gear.Targets.ReadingBoard;
using ForeverAtlas.Staleness;

namespace ForeverAtlas.Progression.Leveling.Investment;

static class InvestmentBags
{
    internal static IObservable<IEnumerable<InvestmentCandidate>> Observe(CharacterDetail character, DatedStorageCapacity? bags, IReadModels models, TimeProvider clock)
    {
        var candidates = CandidateSizes(character, bags).ToArray();
        if (candidates.Length == 0) return Observable.Return<IEnumerable<InvestmentCandidate>>([]);

        var market = OwnAuction.MarketOf(character);
        var ids = candidates.Select(candidate => candidate.Id).ToArray();
        var prices = market is null ? Observable.Return<IEnumerable<ItemSourceObservations>>([]) :
            models.Observe<ItemSourceObservations>(row => row.MarketKey == market && ids.Contains(row.ItemId));
        var catalog = models.Observe<ItemInfo>(row => row.WorkspaceId == character.WorkspaceId && ids.Contains(row.Observation.ItemId));
        return Observable.CombineLatest(prices, catalog, Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)), (rows, items, _) =>
            PriceCandidates(character, bags?.ObservedAt, candidates, rows, items, clock.GetUtcNow()));
    }

    // Compare a second copy of a currently worn general bag against one empty or smaller general bag slot.
    // Never treat specialty slots, the backpack, or observed vendor SELL values as purchase evidence.
    static IEnumerable<(int Id, int ExtraSlots)> CandidateSizes(CharacterDetail character, DatedStorageCapacity? bags)
    {
        if (bags is not { ObservedAt: not null } || !BagFamilies.CoversBags(bags.Slots.Containers)) return [];
        var replaceable = bags.Slots.Containers.Where(row => row.Id is >= 1 and <= 4 && (row.Slots == 0 || BagFamilies.IsGeneral(row))).ToArray();
        var smallest = replaceable.Select(row => row.Slots).Min();
        return replaceable.Where(row => row.BagItemId is not null).GroupBy(row => row.BagItemId!.Value)
            .Where(group => group.Select(row => row.Slots).Distinct().Count() == 1 && group.First().Slots > smallest)
            .Where(group => character.Bags?.Items?.Any(item => item.ItemId == group.Key) != true && character.Bank?.Items?.Any(item => item.ItemId == group.Key) != true)
            .Select(group => (Id: group.Key, ExtraSlots: group.First().Slots!.Value - smallest!.Value))
            .OrderByDescending(row => row.ExtraSlots).ThenBy(row => row.Id);
    }

    static IEnumerable<InvestmentCandidate> PriceCandidates(CharacterDetail character, DateTimeOffset? sizeObservedAt,
        (int Id, int ExtraSlots)[] candidates, IEnumerable<ItemSourceObservations> prices, IEnumerable<ItemInfo> catalog, DateTimeOffset now)
    {
        if (!InvestmentEvidence.IsRecent(sizeObservedAt, now)) return [];
        var asks = prices.ToDictionary(row => row.ItemId, row => GearTargetAsk.From(row.Sources, character.IsDemo, now));
        var byId = catalog.ToDictionary(row => row.Observation.ItemId, row => row.Observation);
        return candidates.Select(candidate =>
        {
            var ask = asks.GetValueOrDefault(candidate.Id);
            if (ask is not null && now - ask.ObservedAt > StalenessLimits.MarketFresh) ask = null;
            var item = byId.GetValueOrDefault(candidate.Id);
            bool? levelMet = item?.RequiredLevel is { } required ? character.Level >= required : null;
            return new InvestmentCandidate("bags", item?.Name, null, candidate.Id, ask?.MinimumCopper, levelMet, "bagAsk", ask?.ObservedAt, candidate.ExtraSlots);
        });
    }
}
