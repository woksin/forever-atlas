using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Progression.RaidPrep.Readiness;

internal sealed record RaidPrepStock(RaidPrepStock.Section Bags, RaidPrepStock.Section Bank, RaidPrepStock.Section Mail, AccountSnapshot? Snapshot = null, CharacterId? CharacterId = null)
{
    // Availability follows the shared rule (AccountSnapshot.BreakdownOf, ADR 0027): mail counts by the workspace policy,
    // fresh and non-COD, for its own character only; auction listings are recoverable at most and never count as ready.
    internal static RaidPrepStock For(CharacterDetail? character, AccountSnapshot? snapshot, DateTimeOffset now) => new(
        Section.From(InventoryLocation.Bags, character?.Bags, now),
        Section.From(InventoryLocation.Bank, character?.Bank, now),
        Section.From(InventoryLocation.Mail, character?.Mail, now),
        character is null ? null : snapshot,
        character?.Id);

    internal RaidPrepItemReadiness Evaluate(RaidPrepRequirement item)
    {
        var bags = Bags.ForItem(item.ItemId);
        var bank = Bank.ForItem(item.ItemId);
        var mail = Mail.ForItem(item.ItemId);
        RaidPrepHolding[] holdings = [bags, bank, mail];
        var observed = holdings.Any(holding => holding.Quantity.HasValue) ? holdings.Sum(holding => holding.Quantity) : null;
        var countsMail = Snapshot?.EffectivePolicy.CountMailAttachments ?? AvailabilityPolicy.Default.CountMailAttachments;
        var countedMail = Snapshot is not null && CharacterId is not null ? Snapshot.BreakdownOf(item.ItemId, CharacterId).Mailbox : 0;
        var usable = FreshCount(bags) + FreshCount(bank) + countedMail;
        var ready = usable >= item.RequiredQuantity;
        var uncountedMail = FreshCount(mail) - countedMail;
        var canCollectMail = !ready && uncountedMail > 0 && usable + uncountedMail >= item.RequiredQuantity;
        // Mail only has to be fresh and complete to confirm a shortage when the policy counts it.
        var confirming = countsMail ? holdings : [bags, bank];
        long? missing = confirming.All(holding => holding.IsFresh && holding.Completeness == SectionCompleteness.Complete)
            ? Math.Max(0, item.RequiredQuantity - usable)
            : null;
        return new(item.ItemId, item.ItemName, item.RequiredQuantity, observed, usable, ready, canCollectMail, missing, holdings);
    }

    internal ConsumableNeed Evaluate(ConsumableGroup group, long target)
    {
        var readings = group.ItemIds.Select(item => Evaluate(new(item, string.Empty, target))).ToArray();
        ConsumableMemberStock[] members = [.. readings.Select(item => new ConsumableMemberStock(item.ItemId, item.ObservedQuantity))];
        var usable = readings.Sum(item => item.FreshUsableQuantity);
        long? shortfall = usable >= target ? 0L : readings.All(item => item.MissingQuantity.HasValue) ? target - usable : null;
        var evidence = readings.SelectMany(item => item.Holdings).Where(holding => holding.Knowledge != Knowledge.Unknown).ToArray();
        return new(group, target, members, ConsumableNeed.Observed(members), shortfall, evidence.Select(holding => holding.ObservedAt).Min())
        {
            FreshUsableQuantity = usable,
            StockIsStale = evidence.Any(holding => holding.Knowledge == Knowledge.Stale)
        };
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
