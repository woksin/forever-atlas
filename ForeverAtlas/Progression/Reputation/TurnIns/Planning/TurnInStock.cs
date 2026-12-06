using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Planning;

internal sealed record TurnInStock(long Fresh, long Possible, bool Exact, TurnInStockEvidence[] Evidence)
{
    internal bool HasEvidence => Exact || Evidence.Any(section => section.ObservedQuantity != null);

    internal static TurnInStock For(AccountSnapshot stock, CharacterDetail recipient, IEnumerable<Holding> itemHoldings)
    {
        var eligibleAlts = stock.Characters.Where(owner => owner.Id != recipient.Id && !TransferScope.Blockers(owner, recipient).Any())
            .Select(owner => owner.Id).ToHashSet();
        var holdings = itemHoldings.Where(row => row.ObservedAt <= stock.Now).ToArray();
        var (fresh, possible) = UsableStock(stock, recipient.Id, eligibleAlts, holdings);
        var bags = Section(stock, holdings, InventoryLocation.Bags, owner => owner.Bags);
        var bank = Section(stock, holdings, InventoryLocation.Bank, owner => owner.Bank);
        var mail = Section(stock, holdings, InventoryLocation.Mail, owner => owner.Mail);
        var sources = stock.Characters.Where(owner => owner.Id == recipient.Id || eligibleAlts.Contains(owner.Id));
        var exact = fresh == possible && sources.All(owner => FreshComplete(owner.Bags, stock.Now) && FreshComplete(owner.Bank, stock.Now)) &&
            (!stock.EffectivePolicy.CountMailAttachments || FreshComplete(recipient.Mail, stock.Now));
        return new(fresh, possible, exact, [bags, bank, mail]);
    }

    static (long Fresh, long Possible) UsableStock(AccountSnapshot stock, CharacterId recipient, HashSet<CharacterId> eligibleAlts, Holding[] holdings)
    {
        long fresh = 0;
        long possible = 0;
        foreach (var holding in holdings.Where(row => row.Knowledge != Knowledge.Unknown && stock.IsAvailableStock(row)))
        {
            var isFresh = holding.Knowledge == Knowledge.Known;
            if (holding.CharacterId == recipient)
            {
                possible += holding.Quantity;
                if (isFresh) fresh += holding.Quantity;
            }
            else if (holding.IsTransferable && eligibleAlts.Contains(holding.CharacterId))
            {
                possible += holding.TransferCandidateQuantity;
                if (isFresh) fresh += holding.UnboundQuantity;
            }
        }
        return (fresh, possible);
    }

    static TurnInStockEvidence Section(AccountSnapshot stock, Holding[] holdings, string location, Func<CharacterDetail, InventorySection?> sectionOf)
    {
        var seen = stock.Characters.Select(sectionOf)
            .Where(section => section is { Completeness: not SectionCompleteness.Unknown } && section.ObservedAt <= stock.Now).ToArray();
        var complete = seen.Length == stock.Characters.Count && seen.All(section => section is { Completeness: SectionCompleteness.Complete, Items: not null });
        var ages = seen.Select(section => section!.ObservedAt).ToArray();
        var quantity = holdings.Where(row => row.Location == location).Sum(row => row.Quantity);
        return new(location, complete || quantity > 0 ? quantity : null, ages.Min(), ages.Max(),
            complete && seen.All(section => FreshComplete(section, stock.Now)));
    }

    static bool FreshComplete(InventorySection? section, DateTimeOffset now) =>
        section is { Completeness: SectionCompleteness.Complete, Items: not null } && section.ObservedAt <= now &&
        Knowledge.Of(section.Completeness, section.ObservedAt, now) == Knowledge.Known;
}
