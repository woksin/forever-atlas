using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Staleness;

namespace ForeverAtlas.Inventory.StockAge.Reviewing;

static class StockAgeRows
{
    const long MaxSafeCopper = 9_007_199_254_740_991;

    internal static StockAgeRow[] From(CharacterDetail[] members, IEnumerable<StockAgeHistory> history,
        IEnumerable<CharacterOutgoingMail> outgoing, IEnumerable<ItemPrice> prices, DateTimeOffset now)
    {
        var histories = history.ToDictionary(row => row.Id);
        var sent = outgoing.ToDictionary(row => row.Id);
        var pricesByItem = prices.ToDictionary(price => (price.MarketKey, price.ItemId));
        var aliases = members.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto);
        return [.. members.Where(row => row.RetiredAt is null).SelectMany(kept =>
        {
            var linked = aliases[kept.Id];
            var character = LinkedObservations.Combine(kept, linked);
            CharacterId[] sources = [kept.Id, .. linked.Select(row => row.Id)];
            var spans = sources.SelectMany(id => histories.GetValueOrDefault(id)?.Sections ?? []).ToArray();
            var stock = ObservedStock.Of(character, now, Sends(character, sources, sent));
            return Describe(character, character.Bags, InventoryContainer.Bags, stock.Bags, spans, pricesByItem, now)
                .Concat(Describe(character, character.Bank, InventoryContainer.Bank, stock.Bank, spans, pricesByItem, now));
        }).OrderByDescending(row => row.Estimate?.TotalCopper).ThenByDescending(row => row.UnchangedHours)
            .ThenBy(row => row.CharacterName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.CharacterId.Value)
            .ThenBy(row => row.ItemId).ThenBy(row => row.Location, StringComparer.Ordinal)];
    }

    internal static IEnumerable<int> PriceableItems(CharacterDetail character) =>
        (character.Bags?.Items ?? []).Concat(character.Bank?.Items ?? []).Where(CanPrice).Select(item => item.ItemId);

    static CharacterOutgoingMail? Sends(CharacterDetail character, CharacterId[] sources, IReadOnlyDictionary<CharacterId, CharacterOutgoingMail> sent)
    {
        var logs = sources.Select(source => sent.GetValueOrDefault(source)).OfType<CharacterOutgoingMail>().ToArray();
        return logs.Length == 0 ? null : new()
        {
            Id = character.Id,
            WorkspaceId = character.WorkspaceId,
            ObservedAt = logs.Max(log => log.ObservedAt),
            Records = [.. logs.SelectMany(log => log.Records).DistinctBy(record => record.RecordId, StringComparer.Ordinal)]
        };
    }

    static IEnumerable<StockAgeRow> Describe(CharacterDetail character, InventorySection? section, InventoryContainer container,
        ObservedContainer stock, StockAgeSection[] history, IReadOnlyDictionary<(MarketKey, int), ItemPrice> prices, DateTimeOffset now)
    {
        if (!stock.Age.IsObserved || section is null) yield break;

        var market = OwnAuction.MarketOf(character);
        var hasDate = section.ObservedAt is { } at && at <= now;
        var complete = section.Completeness == SectionCompleteness.Complete;
        // Do not splice spans across linked streams. Ambiguous provenance gives the row no age.
        var matching = hasDate && complete ? history.Where(snapshot => snapshot.Complete && snapshot.Container == container &&
            snapshot.At == section.ObservedAt && snapshot.Source == section.Source).Take(2).ToArray() : [];
        var spans = matching.Length == 1 ? matching[0].Counts.ToDictionary(count => count.ItemId) : null;
        var knowledge = hasDate ? stock.Age.Knowledge : Knowledge.Unknown;
        var priceable = complete && knowledge == Knowledge.Known && !character.IsDemo
            ? (section.Items ?? []).Where(item => item.Bound == false && item.Quantity > 0).ToLookup(item => item.ItemId) : null;
        foreach (var (itemId, quantity) in stock.Quantities)
        {
            var span = spans?.GetValueOrDefault(itemId);
            var unchanged = span is { Since: { } since } && span.Quantity == quantity && matching[0].At > since
                ? (long?)(matching[0].At - since).TotalHours : null;
            var price = market is null ? null : prices.GetValueOrDefault((market, itemId));
            var estimate = priceable is null ? null
                : Estimate(price, PricedQuantity(priceable[itemId], stock.Quantity(itemId, bound: false)), now);
            yield return new(character.Id, character.Name.Value, itemId, price is { IsFixture: false } ? price.ItemName : null,
                container == InventoryContainer.Bags ? "bags" : "bank", quantity, knowledge, !complete, section.Source,
                section.ObservedAt, unchanged, estimate);
        }
    }

    static bool CanPrice(ObservedItem item) => item.ItemId > 0 && item.Quantity > 0 && item is { Bound: false, SuffixFree: true };

    static long PricedQuantity(IEnumerable<ObservedItem> unbound, long afterSends)
    {
        // A retained send may have used a plain item. Only value the portion that must still be plain.
        var otherUnbound = unbound.Where(item => item.SuffixFree != true).Sum(item => (long)item.Quantity);
        return Math.Max(0, afterSends - otherUnbound);
    }

    static StockAgeValue? Estimate(ItemPrice? price, long quantity, DateTimeOffset now)
    {
        if (quantity <= 0 || price is not { IsFixture: false,
            FactType: FactTypes.Observed or FactTypes.Community or FactTypes.Official } ||
            price.ObservedAt > now || now - price.ObservedAt > StalenessLimits.MarketFresh) return null;

        var unit = price.SupportedReference();
        if (unit is not > 0 || quantity > MaxSafeCopper / unit.Value) return null;
        return new(quantity * unit.Value, unit.Value, quantity, price.MarketKey.Value, price.ProviderId.Value, price.ObservedAt);
    }
}
