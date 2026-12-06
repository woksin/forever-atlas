using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Planning;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Transfers.Checklist;

internal sealed class ChecklistStock(int itemId, TransferRoster roster, TransferIntent intent, DateTimeOffset now, int? stackSize)
{
    internal SourceStock[] Read(IReadOnlyDictionary<CharacterId, CharacterOutgoingMail> outgoing,
        IReadOnlyDictionary<CharacterId, CharacterStorageCapacity> capacities) =>
        [.. roster.Characters.Select(character => ReadCharacter(character, outgoing.GetValueOrDefault(character.Id), capacities.GetValueOrDefault(character.Id)))];

    internal long Limit(SourceStock[] stock, long shortfall, long countedClaims)
    {
        // The requested top-up serves a counted need. Other claims still need backing from dated stock.
        return Math.Min(shortfall, Math.Max(0, stock.Sum(source => source.Held) - Math.Max(0, countedClaims - shortfall)));
    }

    internal IEnumerable<ChecklistOffer> Offers(SourceStock[] stock)
    {
        var byId = stock.ToDictionary(source => source.Id);
        var kept = stock.ToDictionary(source => source.Id, source => Math.Min(source.Held, source.Need?.Quantity ?? 0));
        foreach (var floor in intent.SharedFloorsFor(itemId).OrderByDescending(floor => floor.Quantity))
            ProtectSharedFloor(floor, byId, kept);

        foreach (var source in stock)
        {
            var free = Math.Min(source.Mailable, source.Held - kept[source.Id]);
            if (free > 0) yield return new(source.Id, source.Name, Math.Min(source.InBags, free), free,
                source.BagsObservedAt, source.BankObservedAt, source.PickupSpaceObservedAt);
        }
    }

    SourceStock ReadCharacter(CharacterDetail character, CharacterOutgoingMail? outgoing, CharacterStorageCapacity? capacity)
    {
        var stock = ObservedStock.Of(character, now, outgoing);
        var bags = FreshQuantity(stock.Bags);
        var bank = IsBankCurrent(stock.Bank, outgoing, itemId, now) ? FreshQuantity(stock.Bank) : 0;
        var need = intent.NeedFor(character.Id, itemId);
        if (character.Id == roster.Recipient.Id || !SameScope(character, roster.Recipient))
            return new(character.Id, character.Name.Value, bags + bank, need, 0, 0, null, null, null);

        var pickup = MailCapacity.Space(capacity?.Bags, InventoryContainer.Bags, now);
        var pickupSlots = MailCapacity.CurrentFree(pickup) ?? 0;
        var pickupLimit = stackSize is { } size ? (long)pickupSlots * size : Math.Min(1, pickupSlots);
        var unboundBags = bags == 0 ? 0 : stock.Bags.Quantity(itemId, false);
        var unboundBank = bank == 0 ? 0 : Math.Min(pickupLimit, stock.Bank.Quantity(itemId, false));
        return new(character.Id, character.Name.Value, bags + bank, need, unboundBags, unboundBank,
            stock.Bags.Age.ObservedAt, stock.Bank.Age.ObservedAt, pickup.ObservedAt);
    }

    long FreshQuantity(ObservedContainer container) => TransferChecklist.Fresh(container.Age, now)
        ? container.Quantities.GetValueOrDefault(itemId) : 0;

    internal static bool IsBankCurrent(ObservedContainer bank, CharacterOutgoingMail? outgoing, int itemId, DateTimeOffset now)
    {
        // The send may have followed a bank withdrawal not present in the last bank snapshot.
        if (outgoing is null || bank.Age.ObservedAt is not { } at || !bank.Quantities.ContainsKey(itemId)) return true;
        return !outgoing.RetainedAt(now).Any(record => record.SentAt > at && record.Items.Any(item => item.ItemId == itemId));
    }

    static void ProtectSharedFloor(ScopedStockFloor floor, Dictionary<CharacterId, SourceStock> stock, Dictionary<CharacterId, long> kept)
    {
        var owners = floor.Owners.Select(id => stock[id]).OrderBy(source => source.Mailable)
            .ThenBy(source => source.Name, StringComparer.Ordinal).ThenBy(source => source.Id.Value).ToArray();
        // Stock earmarked for consumption cannot also satisfy a holding goal.
        var remaining = floor.Quantity - owners.Sum(source => Math.Max(0, kept[source.Id] - (source.Need?.Craft ?? 0)));
        foreach (var source in owners)
        {
            if (remaining <= 0) break;
            var protect = Math.Min(remaining, source.Held - kept[source.Id]);
            kept[source.Id] += protect;
            remaining -= protect;
        }
    }

    internal static bool SameScope(CharacterDetail source, CharacterDetail recipient) =>
        Realm(source) is { } realm && string.Equals(realm, Realm(recipient), StringComparison.OrdinalIgnoreCase) &&
        !TransferScope.Blockers(source, recipient).Any();

    static string? Realm(CharacterDetail character) => KnownRealm(character.ClientBuild?.NormalizedRealm) ?? KnownRealm(character.ClientBuild?.Realm);

    static string? KnownRealm(string? value) => !string.IsNullOrWhiteSpace(value) && !string.Equals(value.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase)
        ? value.Trim() : null;

    internal sealed record SourceStock(CharacterId Id, string Name, long Held, TransferNeed? Need, long InBags, long InBank,
        DateTimeOffset? BagsObservedAt, DateTimeOffset? BankObservedAt, DateTimeOffset? PickupSpaceObservedAt)
    {
        internal long Mailable => InBags + InBank;
    }
}

internal sealed record ChecklistOffer(CharacterId Id, string Name, long InBags, long Quantity,
    DateTimeOffset? BagsObservedAt, DateTimeOffset? BankObservedAt, DateTimeOffset? PickupSpaceObservedAt)
{
    internal TransferChecklistStep Step(long quantity)
    {
        var fromBank = Math.Max(0, quantity - InBags);
        return new(Id, Name, quantity, fromBank, quantity > fromBank ? BagsObservedAt : null,
            fromBank > 0 ? BankObservedAt : null, fromBank > 0 ? PickupSpaceObservedAt : null);
    }
}
