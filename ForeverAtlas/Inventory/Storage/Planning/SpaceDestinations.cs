using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Inventory.Transfers.Checklist;

namespace ForeverAtlas.Inventory.Storage.Planning;

sealed class SpaceDestinations
{
    readonly CharacterDetail _source;
    readonly CharacterDetail[] _characters;
    readonly IReadOnlyDictionary<CharacterId, CharacterStorageCapacity> _capacities;
    readonly IReadOnlyDictionary<CharacterId, CharacterOutgoingMail> _outgoing;
    readonly TransferIntent _intent;
    readonly DateTimeOffset _now;
    readonly DestinationStock[] _alts;
    readonly ILookup<CharacterId?, int> _pending;

    internal SpaceDestinations(CharacterDetail source, CharacterDetail[] characters,
        IReadOnlyDictionary<CharacterId, CharacterStorageCapacity> capacities,
        IReadOnlyDictionary<CharacterId, CharacterOutgoingMail> outgoing, TransferIntent intent, DateTimeOffset now)
    {
        (_source, _characters, _capacities, _outgoing, _intent, _now) = (source, characters, capacities, outgoing, intent, now);
        _alts = [.. characters.Where(character => character.Id != source.Id && ChecklistStock.SameScope(source, character))
            .Select(Describe).Where(destination => destination.BagFree > 0)
            .OrderBy(row => row.Character.Name.Value, StringComparer.Ordinal).ThenBy(row => row.Character.Id.Value)];
        _pending = InTransitMailRules.Compose(outgoing.Values, characters, now)
            .SelectMany(mail => mail.Items.Select(item => (mail.RecipientId, item.ItemId))).ToLookup(row => row.RecipientId, row => row.ItemId);
    }

    internal Move? Needed(int itemId, int? stackSize, SpaceStack[] stacks, long countedClaims)
    {
        var mailable = stacks.Where(stack => stack.Item.Bound == false).ToArray();
        if (mailable.Length == 0) return null;
        return _alts.Select(alt => TopUp(alt, itemId, stackSize, mailable, countedClaims)).OfType<Move>()
            .OrderByDescending(move => move.Slots).ThenByDescending(move => move.Quantity).FirstOrDefault();
    }

    Move? TopUp(DestinationStock alt, int itemId, int? stackSize, SpaceStack[] stacks, long countedClaims)
    {
        var recipient = alt.Character;
        if (_intent.NeedFor(recipient.Id, itemId) is not { } need || !HasCompleteStock(alt.Stock)) return null;
        if (HasMail(alt, itemId) || !ChecklistStock.IsBankCurrent(alt.Stock.Bank, _outgoing.GetValueOrDefault(recipient.Id), itemId, _now)) return null;
        var shortfall = need.Quantity - alt.Stock.Quantity(itemId);
        if (shortfall <= 0) return null;
        var stock = new ChecklistStock(itemId, new(recipient, _characters), _intent, _now, stackSize);
        var donors = stock.Read(_outgoing, _capacities);
        var bagOffer = stock.Offers(donors).FirstOrDefault(offer => offer.Id == _source.Id)?.InBags ?? 0;
        var limit = Math.Min(stock.Limit(donors, shortfall, countedClaims), bagOffer);
        return Fit("mail", stacks, recipient.Name.Value, alt.BagFree, limit);
    }

    internal Move? Bank(int itemId, SpaceStack[] stacks, bool canSendToAlt)
    {
        var ownSpace = BankFree(_capacities.GetValueOrDefault(_source.Id)?.Bank);
        if (ownSpace > 0) return Fit("bank", stacks, null, ownSpace, long.MaxValue);
        if (!canSendToAlt) return null;
        var mailable = stacks.Where(stack => stack.Item.Bound == false).ToArray();
        return _alts.Where(alt => alt.Character.Roles?.Contains(CharacterRole.Banker) == true && !HasMail(alt, itemId))
            .Select(alt => Fit("bankAlt", mailable, alt.Character.Name.Value, Math.Min(alt.BankFree, alt.BagFree), long.MaxValue))
            .OfType<Move>().OrderByDescending(move => move.Slots).FirstOrDefault();
    }

    DestinationStock Describe(CharacterDetail character)
    {
        var capacity = _capacities.GetValueOrDefault(character.Id);
        var bags = MailCapacity.Space(capacity?.Bags, InventoryContainer.Bags, _now);
        return new(character, ObservedStock.Of(character, _now, _outgoing.GetValueOrDefault(character.Id)),
            MailCapacity.CurrentFree(bags) ?? 0, BankFree(capacity?.Bank));
    }

    int BankFree(DatedStorageCapacity? bank) => bank is not null && SpaceCapacity.Current(bank.ObservedAt, _now)
        ? bank.Slots.Containers.Where(BagFamilies.IsGeneral).Sum(row => row.FreeSlots ?? 0) : 0;

    bool HasMail(DestinationStock alt, int itemId) => _pending[alt.Character.Id].Contains(itemId) ||
        (alt.Character.Mail is { ObservedAt: { } at } inbox && TransferChecklist.RecentMail(at, _now) &&
            inbox.Items?.Any(item => item.ItemId == itemId && item.Quantity > 0) == true);

    bool HasCompleteStock(ObservedStock stock) => Complete(stock.Bags.Age) && Complete(stock.Bank.Age);

    bool Complete(ObservedSectionAge age) => age.Completeness == SectionCompleteness.Complete && TransferChecklist.Fresh(age, _now);

    static Move? Fit(string kind, IEnumerable<SpaceStack> stacks, string? destination, int slots, long limit)
    {
        long quantity = 0;
        var used = 0;
        // A partial transfer leaves the original slot occupied. Take whole stacks, smallest first to free the most slots.
        foreach (var stack in stacks.OrderBy(stack => stack.Item.Quantity))
        {
            if (used == slots || stack.Item.Quantity > limit - quantity) break;
            quantity += stack.Item.Quantity;
            used++;
        }
        return used == 0 ? null : new(kind, destination, quantity, used);
    }

    sealed record DestinationStock(CharacterDetail Character, ObservedStock Stock, int BagFree, int BankFree);
}

sealed record Move(string Kind, string? Destination, long Quantity, int Slots);
