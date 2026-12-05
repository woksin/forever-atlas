using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Staleness;

namespace ForeverAtlas.Inventory.Stock.Claims;

internal sealed class StockHoldings(AccountSnapshot snapshot)
{
    readonly ILookup<int, Holding> _byItem = ActiveHoldings(snapshot).ToLookup(holding => holding.ItemId);

    internal StockObservation[] BagsAndBank(int itemId)
    {
        var stock = _byItem[itemId].Where(holding => holding.IsTransferable)
            .ToDictionary(holding => (holding.CharacterId, holding.Location), holding => holding.Quantity);
        return [.. snapshot.Characters.SelectMany(character => new[]
        {
            Section(character, InventoryLocation.Bags, character.Bags, stock.GetValueOrDefault((character.Id, InventoryLocation.Bags))),
            Section(character, InventoryLocation.Bank, character.Bank, stock.GetValueOrDefault((character.Id, InventoryLocation.Bank)))
        })];
    }

    internal IEnumerable<StockObservation> Elsewhere(int itemId) => _byItem[itemId].Where(holding => !holding.IsTransferable)
        .GroupBy(holding => (holding.CharacterId, holding.Location))
        .Select(group => OtherHolding(group.First(), group.Sum(holding => holding.Quantity)));

    internal static bool HasDatedQuantity(StockObservation section) => section.Quantity is not null && section.Knowledge != Knowledge.Unknown;
    internal static bool IsComplete(StockObservation section) => section.Completeness == SectionCompleteness.Complete;
    internal static bool IsFresh(StockObservation section) => section.Knowledge == Knowledge.Known;

    static IEnumerable<Holding> ActiveHoldings(AccountSnapshot snapshot)
    {
        var active = snapshot.Characters.Select(character => character.Id).ToHashSet();
        return snapshot.Holdings.Where(holding => active.Contains(holding.CharacterId));
    }

    StockObservation OtherHolding(Holding holding, long quantity)
    {
        var knowledge = holding.ObservedAt > snapshot.Now ? Knowledge.Unknown : holding.Knowledge;
        if (holding.Location == InventoryLocation.Mail && snapshot.Now - holding.ObservedAt > StalenessLimits.Mailbox)
            knowledge = Knowledge.Stale;
        return new(holding.CharacterId, holding.CharacterName, holding.Location, quantity, holding.ObservedAt, holding.Completeness, knowledge, false);
    }

    StockObservation Section(CharacterDetail character, string location, InventorySection? section, long quantity)
    {
        var completeness = section?.Completeness ?? SectionCompleteness.Unknown;
        var date = section?.ObservedAt;
        var knowledge = date > snapshot.Now ? Knowledge.Unknown : Knowledge.Of(completeness, date, snapshot.Now);
        return new(character.Id, character.Name.Value, location, DatedQuantity(section, quantity), date, completeness, knowledge, true);
    }

    static long? DatedQuantity(InventorySection? section, long quantity)
    {
        if (section?.Items is null || section.Completeness == SectionCompleteness.Unknown) return null;
        return quantity == 0 && section.Completeness == SectionCompleteness.Partial ? null : quantity;
    }
}
EOF