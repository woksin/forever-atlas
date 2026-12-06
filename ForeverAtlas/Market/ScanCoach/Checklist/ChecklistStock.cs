using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market.Auctions.Monitoring;

namespace ForeverAtlas.Market.ScanCoach.Checklist;

internal sealed class ChecklistStock
{
    readonly CharacterDetail[] _characters;
    readonly Dictionary<CharacterId, CharacterOutgoingMail> _sends;

    internal ChecklistStock(MarketKey market, IEnumerable<CharacterDetail> roster, IEnumerable<CharacterOutgoingMail> sends)
    {
        var members = roster.ToArray();
        _characters = [.. LinkedObservations.Active(members).Where(character => OwnAuction.MarketOf(character) == market)];
        _sends = LinkedObservations.ForActive(members, sends, log => log.Id, CombineSends).ToDictionary(log => log.Id);
    }

    internal IReadOnlyDictionary<int, ChecklistHolding> At(DateTimeOffset now) => _characters
        .SelectMany(character => StockIn(character, now)).GroupBy(holding => holding.ItemId)
        .ToDictionary(group => group.Key, group =>
        {
            var quantity = group.Sum(row => row.Quantity);
            return new ChecklistHolding(quantity > 0 ? quantity : null, group.Min(row => row.PricedAt));
        });

    IEnumerable<(int ItemId, long Quantity, DateTimeOffset? PricedAt)> StockIn(CharacterDetail character, DateTimeOffset now)
    {
        var stock = ObservedStock.Of(character, now, _sends.GetValueOrDefault(character.Id));
        return Count(character.Bags, stock.Bags, now).Concat(Count(character.Bank, stock.Bank, now));
    }

    static IEnumerable<(int ItemId, long Quantity, DateTimeOffset? PricedAt)> Count(
        InventorySection? section, ObservedContainer stock, DateTimeOffset now)
    {
        var pricedAt = stock.Age is { Knowledge: Knowledge.Known, Completeness: SectionCompleteness.Complete, ObservedAt: { } at }
            && at > DateTimeOffset.UnixEpoch && at <= now ? at : (DateTimeOffset?)null;
        var otherUnbound = pricedAt is null ? null : (section?.Items ?? []).Where(item => item.Quantity > 0 && item.Bound == false && item.SuffixFree != true)
            .GroupBy(item => item.ItemId).ToDictionary(items => items.Key, items => items.Sum(item => (long)item.Quantity));
        foreach (var itemId in stock.Quantities.Keys.Where(id => id > 0))
        {
            // A send may have used a plain stack; value only the unbound plain quantity that must remain.
            var priced = otherUnbound is null ? 0 : Math.Max(0, stock.Quantity(itemId, bound: false) - otherUnbound.GetValueOrDefault(itemId));
            yield return (itemId, priced, priced > 0 ? pricedAt : null);
        }
    }

    static CharacterOutgoingMail? CombineSends(CharacterId id, CharacterOutgoingMail[] logs) => logs.Length == 0
        ? null
        : new()
        {
            Id = id, WorkspaceId = logs[0].WorkspaceId, ObservedAt = logs.Max(log => log.ObservedAt),
            Records = [.. logs.SelectMany(log => log.Records).DistinctBy(record => record.RecordId, StringComparer.Ordinal)]
        };
}

internal sealed record ChecklistHolding(long? PricedQuantity, DateTimeOffset? OldestPricedAt);
