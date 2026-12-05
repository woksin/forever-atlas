using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Progression.RaidPrep.Readiness;

internal sealed record RaidPrepStock(RaidPrepStock.Section Bags, RaidPrepStock.Section Bank, RaidPrepStock.Section Mail)
{
    internal static RaidPrepStock For(CharacterDetail? character, DateTimeOffset now) => new(
        Section.From(InventoryLocation.Bags, character?.Bags, now),
        Section.From(InventoryLocation.Bank, character?.Bank, now),
        Section.From(InventoryLocation.Mail, character?.Mail, now));

    internal RaidPrepItemReadiness Evaluate(RaidPrepRequirement item)
    {
        var bags = Bags.ForItem(item.ItemId);
        var bank = Bank.ForItem(item.ItemId);
        var mail = Mail.ForItem(item.ItemId);
        RaidPrepHolding[] holdings = [bags, bank, mail];
        var observed = holdings.Any(holding => holding.Quantity.HasValue) ? holdings.Sum(holding => holding.Quantity) : null;
        var usable = FreshCount(bags) + FreshCount(bank);
        var ready = usable >= item.RequiredQuantity;
        var canCollectMail = !ready && usable + FreshCount(mail) >= item.RequiredQuantity;
        long? missing = holdings.All(holding => holding.IsFresh && holding.Completeness == SectionCompleteness.Complete)
            ? Math.Max(0, item.RequiredQuantity - usable - FreshCount(mail))
            : null;
        return new(item.ItemId, item.ItemName, item.RequiredQuantity, observed, usable, ready, canCollectMail, missing, holdings);
    }

    static long FreshCount(RaidPrepHolding holding) => holding.IsFresh ? holding.Quantity.GetValueOrDefault() : 0;

    internal sealed record Section(string Location, string State, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt, IReadOnlyDictionary<int, long> Counts)
    {
        internal static Section From(string location, InventorySection? section, DateTimeOffset now)
        {
            var state = Knowledge.Of(section?.Completeness, section?.ObservedAt, now);
            IEnumerable<ObservedItem> items = state == Knowledge.Unknown ? [] : section?.Items ?? [];
            return new(location, state, section?.Completeness, section?.ObservedAt,
                items.Where(item => item.Quantity > 0).GroupBy(item => item.ItemId)
                    .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity)));
        }

        internal RaidPrepHolding ForItem(int itemId) => new(Location,
            Counts.TryGetValue(itemId, out var count) ? count : State != Knowledge.Unknown && Completeness == SectionCompleteness.Complete ? 0L : null,
            State, Completeness, ObservedAt);
    }
}
