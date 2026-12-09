using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.DataStore;

sealed class DataStoreObservations
{
    const int MaxRows = 5000;
    const int MaxSlotsPerContainer = 256;
    const long MaxLuaInteger = (1L << 53) - 1;
    const SectionCompleteness Partial = SectionCompleteness.Partial;
    readonly IReadOnlyDictionary<string, DataStoreTable> _roots;

    internal DataStoreObservations(IReadOnlyDictionary<string, DataStoreTable> roots, HashSet<int> activeIds)
    {
        _roots = roots;
        foreach (var (name, root) in roots)
        {
            if (name == "DataStore_CharacterIDs") continue;
            if (root.Values.Keys.Any(key => DataStoreTable.PositiveInt(key) is not { } id || !activeIds.Contains(id)))
            {
                throw new InvalidSavedVariablesException("A module refers to a character not in DataStore.lua. Choose files from the same account and save.");
            }
        }
    }

    internal ExportedSections For(int id)
    {
        var containers = Row("DataStore_Containers_Characters", id)?.Table("Containers");
        var bags = ReadContainers(containers, 0, 5);
        var bank = ReadContainers(containers, 6, 12, Row("DataStore_Containers_Banks", id));
        return new(Bags: bags, Bank: bank, Mail: ReadMail(Row("DataStore_Mails_Characters", id)),
            Auctions: ReadAuctions(id), Currency: ReadCurrency(id));
    }

    static ExportedInventory? ReadContainers(DataStoreTable? containers, int first, int last, DataStoreTable? mainBank = null)
    {
        var items = new List<ObservedItem>();
        var scanned = false;
        for (var bag = first; bag <= last; bag++)
        {
            var container = containers?.AtTable(bag);
            if (container?.Integer("info") is null) continue;
            scanned = true;
            ReadSlots(container, FormattableString.Invariant($"{(first == 0 ? "bag" : "bank")}-{bag}"), items);
        }
        var free = mainBank?.Integer("freeslots");
        if (mainBank is null || free is not >= 0)
            return scanned ? new(Partial, null, items) : null;

        ReadSlots(mainBank, "bank-main", items);
        // The writer gives a free count for the main bank, not a total or counts for its attached bags.
        StorageCapacityObservation? capacity = free <= MaxSlotsPerContainer
            ? new(false, [new(StorageCapacityObservation.MainBankId, null, (int)free.Value, null, null)])
            : null;
        return new(Partial, null, items, Capacity: capacity);
    }

    static void ReadSlots(DataStoreTable container, string location, List<ObservedItem> items)
    {
        var slots = container.Table("items");
        if (slots is null) throw new InvalidSavedVariablesException("A scanned DataStore container does not have an items table.");
        var links = container.Table("links");
        if (links is null || slots.Values.Count > MaxSlotsPerContainer)
        {
            throw new InvalidSavedVariablesException("A scanned DataStore container does not have the expected slot layout.");
        }

        foreach (var (key, value) in slots.Values)
        {
            if (DataStoreTable.PositiveInt(key) is not { } slot || slot > MaxSlotsPerContainer || value is not LuaNumber { Integer: long packed })
            {
                throw new InvalidSavedVariablesException("A DataStore container has an invalid item slot.");
            }
            var id = packed >> 16;
            var count = (int)(packed & 0xffff);
            if (id is <= 0 or > int.MaxValue || count == 0) continue;
            if (IsItemLink(links.At(slot), id)) items.Add(new((int)id, FormattableString.Invariant($"datastore:{location}:{slot}"), count));
        }
    }

    static bool IsItemLink(LuaValue? link, long id)
    {
        // Pet records store a texture instead of an item id. Require the item link to corroborate the packed id.
        var prefix = FormattableString.Invariant($"|Hitem:{id}");
        if (link is not LuaString { Value: var text }) return false;
        var index = text.IndexOf(prefix, StringComparison.Ordinal);
        return index >= 0 && index + prefix.Length < text.Length && text[index + prefix.Length] is ':' or '|';
    }

    static ExportedInventory? ReadMail(DataStoreTable? row)
    {
        var mail = row?.Table("Mails");
        if (mail is null) return null;

        var items = new List<ObservedItem>();
        foreach (var entry in mail.Rows(MaxRows))
        {
            var attachment = DataStoreTable.AsTable(entry)!;
            var id = DataStoreTable.PositiveInt(attachment.Field("itemID"));
            var count = DataStoreTable.PositiveInt(attachment.Field("count"));
            if (id is null || count is null) continue;
            if (IsItemLink(attachment.Field("link"), id.Value)) items.Add(new(id.Value, "datastore:mail", count.Value));
        }
        // The writer can append sent/returned mail, and doesn't preserve COD. No expiry or availability facts.
        return items.Count != 0 ? new(Partial, null, items) : null;
    }

    ExportedAuctions? ReadAuctions(int id)
    {
        var rows = Row("DataStore_Auctions_AuctionsList", id);
        if (rows is null)
        {
            // An empty last scan is represented by a missing listing table. No time is assigned to it.
            return Row("DataStore_Auctions_Characters", id)?.Integer("lastAuctionsScan") is > 0 ? new(Partial, null, []) : null;
        }

        var seenIds = new HashSet<long>();
        var listings = new List<ObservedAuctionListing>();
        foreach (var row in rows.Rows(MaxRows))
        {
            if (row is not LuaString entry || ReadListing(entry.Value) is not { } listing)
            {
                throw new InvalidSavedVariablesException("A DataStore own-auction row does not use the supported eight-field layout.");
            }
            if (listing.AuctionId is null || seenIds.Add(listing.AuctionId.Value)) listings.Add(listing);
        }
        // One scan updates only one AH zone; the file does not say which zone the timestamp belongs to.
        return new(Partial, null, listings);
    }

    static ObservedAuctionListing? ReadListing(string row)
    {
        var fields = row.Split('|', 9);
        // Bidder and bid are not used. The duration is not tied to an individual row's scan time.
        if (fields is not ["0" or "1", var item, var count, _, _, var price, _, var auction]) return null;
        if (!TryStackNumber(item, out var itemId) || !TryStackNumber(count, out var quantity)) return null;
        if (!TryNumber(price, out var buyout) || !TryNumber(auction, out var auctionId)) return null;

        return new(itemId, quantity, auctionId > 0 ? auctionId : null, buyout > 0 ? buyout : null, null);
    }

    ExportedCurrency? ReadCurrency(int id)
    {
        var copper = Row("DataStore_Characters_Info", id)?.Integer("money");
        var row = Row("DataStore_Currencies_Characters", id);
        var totals = row?.Table("Totals");
        var currencies = totals is null ? null : ReadCurrencyTotals(totals);
        if (copper is < 0 or > MaxLuaInteger) throw new InvalidSavedVariablesException("A DataStore copper balance is outside the supported range.");
        if (copper is null && currencies is null) return null;

        // Copper and currency IDs share a section. Neither scan dates the whole section.
        return new(Partial, null, copper is { } amount ? new Copper(amount) : null, currencies);
    }

    static ObservedCurrency[]? ReadCurrencyTotals(DataStoreTable totals)
    {
        if (totals.Values.Count > MaxRows) throw new InvalidSavedVariablesException("The DataStore currency section has too many rows.");
        var currencies = new List<ObservedCurrency>();
        foreach (var (key, value) in totals.Values)
        {
            if (DataStoreTable.PositiveInt(key) is not { } id || value is not LuaNumber { Integer: long packed } || packed < 0)
            {
                throw new InvalidSavedVariablesException("A DataStore currency total does not use the supported packed layout.");
            }
            currencies.Add(new(id, null, packed & 0xfffff));
        }
        return currencies.Count == 0 ? null : [.. currencies.OrderBy(currency => currency.CurrencyId)];
    }

    DataStoreTable? Row(string root, int id) => _roots.GetValueOrDefault(root)?.AtTable(id);

    static bool TryStackNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;

    static bool TryNumber(string text, out long number) =>
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
