using System.Globalization;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Ledger;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Instances.RaidNightCost;

internal sealed class RaidNightPricing(WorkspaceId workspace, IEnumerable<IItemPriceLookup> lookups)
{
    internal async Task<IEnumerable<RaidNightCostReading>> Value(RaidNightEvidence[] nights, IEnumerable<ObservedVendorFloor> floors, DateTimeOffset now)
    {
        var vendor = floors.Select(floor => floor.Quote).Where(quote => !quote.IsFixture && quote.ObservedAt <= now)
            .ToDictionary(quote => quote.ItemId);
        var markets = new Dictionary<MarketKey, Dictionary<int, ItemPriceQuote>>();
        foreach (var group in nights.Where(night => night.Uses.Length > 0).GroupBy(night => MarketFor(night.Owner)))
        {
            if (group.Key is not { } market) continue;
            var items = group.SelectMany(night => night.Uses).Select(use => use.ItemId).Distinct().ToArray();
            var quotes = new Dictionary<int, ItemPriceQuote>();
            foreach (var lookup in lookups)
                foreach (var (id, quote) in await lookup.GetQuotes(market.Value, items, workspace))
                    if (quote is { IsFixture: false } && (quote.AskCopper is > 0 || quote.ReferenceCopper is > 0) &&
                        quote.ObservedAt <= now && now - quote.ObservedAt <= StalenessLimits.MarketStale)
                        quotes.TryAdd(id, quote);
            markets.Add(market, quotes);
        }

        return [.. nights.Select(night =>
        {
            var market = MarketFor(night.Owner);
            return Reading(night, market, market is null ? null : markets.GetValueOrDefault(market), vendor);
        })];
    }

    static RaidNightCostReading Reading(RaidNightEvidence night, MarketKey? market, IReadOnlyDictionary<int, ItemPriceQuote>? quotes,
        IReadOnlyDictionary<int, VendorFloorQuote> vendor)
    {
        var consumables = night.Uses.GroupBy(use => use.ItemId).OrderBy(group => group.Key)
            .Select(group => Consumable(group.Key, group.LongCount(), quotes?.GetValueOrDefault(group.Key))).ToArray();
        var loot = night.Recaps.SelectMany(recap => recap.Loot).GroupBy(item => item.ItemId).OrderBy(group => group.Key)
            .Select(group => Loot(group.Key, group.Sum(item => (long)item.Quantity), vendor.GetValueOrDefault(group.Key))).ToArray();
        var repair = night.Cash.Where(row => row.Category == LedgerCategory.Repairs).ToArray();
        var repairSpend = Sum(repair.Select(row => Exact(row.Amount.Value)));
        var gdkpPaid = Sum(night.Cash.Where(row => row.Category == LedgerCategory.Gdkp).Select(row => Exact(row.Amount.Value)));
        var consumableValue = Sum(consumables.Select(item => item.Value));
        var lootValue = Sum(loot.Select(item => item.Value));
        var coinRecaps = night.Recaps.Where(recap => recap.GoldCopper.HasValue).ToArray();
        var lootCoin = Sum(coinRecaps.Select(recap => Exact(recap.GoldCopper)));
        var knownCosts = Sum([consumableValue, repairSpend, gdkpPaid]);
        var knownLoot = Sum([lootValue, lootCoin]);
        var comparison = knownCosts is { } cost && knownLoot is { } value
            ? new RaidNightRange(cost.LowCopper - value.HighCopper, cost.HighCopper - value.LowCopper) : null;
        RaidNightAttendance[] attendance = [.. night.Entries.Select(entry => new RaidNightAttendance(entry.Raid?.Name, entry.Raid?.InstanceId, entry.At))];
        return new(night.Owner.Id, night.Owner.Name, new RaidNightDate(night.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)), attendance, market,
            consumables, consumableValue, repairSpend, repair.Select(row => (DateTimeOffset?)row.HappenedAt).Max(),
            Exact(night.RepairQuote?.Copper), night.RepairQuote?.ObservedAt, gdkpPaid, loot, lootValue, lootCoin,
            coinRecaps.Select(recap => recap.ExitedAt).Max(), comparison);
    }

    static MarketKey? MarketFor(CharacterDetail character) =>
        character.ConflictingRuleset is null ? OwnAuction.MarketOf(character) : null;

    static RaidNightItem Consumable(int id, long quantity, ItemPriceQuote? quote)
    {
        long[] prices = [.. new[] { quote?.AskCopper, quote?.ReferenceCopper }.OfType<long>().Where(unit => unit > 0)];
        var range = prices.Length > 0 && prices.Max() <= VendorFloorQuote.MaxSafeCopper / quantity
            ? new RaidNightRange(prices.Min() * quantity, prices.Max() * quantity) : null;
        return new(id, quantity, range, range is null ? null : quote?.Source, range is null ? null : quote?.ObservedAt);
    }

    static RaidNightItem Loot(int id, long quantity, VendorFloorQuote? quote)
    {
        // No auction estimate without item tradeability and loot binding evidence. Zero vendor value cannot price the loot.
        var value = quote is { UnitCopper: > 0 } ? Exact(quote.TotalFor(quantity)) : null;
        return new(id, quantity, value, value is null ? null : quote?.Source, value is null ? null : quote?.ObservedAt);
    }

    static RaidNightRange? Exact(long? copper) => copper is >= 0 and <= VendorFloorQuote.MaxSafeCopper
        ? new(copper.Value, copper.Value) : null;

    static RaidNightRange? Sum(IEnumerable<RaidNightRange?> parts)
    {
        long low = 0, high = 0;
        var hasKnown = false;
        foreach (var part in parts.OfType<RaidNightRange>())
        {
            if (part.HighCopper > VendorFloorQuote.MaxSafeCopper - high) return null;
            hasKnown = true;
            low += part.LowCopper;
            high += part.HighCopper;
        }
        return hasKnown ? new(low, high) : null;
    }
}
