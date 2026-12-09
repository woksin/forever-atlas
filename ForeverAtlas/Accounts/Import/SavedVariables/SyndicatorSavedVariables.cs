using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Validation;
using Cratis.Monads;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>
/// A Syndicator <c>SYNDICATOR_DATA</c> SavedVariables file read into inventory sections per Syndicator character.
/// The layout was read from the published Syndicator release 294 (see docs/integrations/syndicator.md); our parser is our own.
/// Syndicator stores no observation time, so every section is partial and has no observed-at.
/// </summary>
/// <param name="DataVersion">The file's own <c>SYNDICATOR_DATA.Version</c>.</param>
/// <param name="ContentHash">Hash of the file content, used to tell batches apart. Not the content itself.</param>
/// <remarks>
/// Verified layout: <c>Characters[key]</c> with <c>bags[bag][slot]</c>, <c>bank[bag][slot]</c>, <c>bankTabs[tab].slots[slot]</c>,
/// <c>mail[n]</c>, <c>auctions[n]</c>, <c>money</c> and <c>details</c>. An item entry has <c>itemID</c> and <c>itemCount</c>; an empty slot is an empty table.
/// </remarks>
/// <param name="Characters">Characters with at least one importable section, in key order.</param>
/// <param name="Skipped">What was left out, by reason, with counts.</param>
/// <param name="Warnings">Notes about the file.</param>
public sealed record SyndicatorFile(
    int DataVersion,
    string ContentHash,
    IReadOnlyList<SyndicatorCharacter> Characters,
    IReadOnlyList<SyndicatorSkipped> Skipped,
    IReadOnlyList<string> Warnings)
{
    public const string Source = "syndicator";
    public const int MaxCharacters = 200;
    const int MaxCharacterEntries = 1000;
    const int MaxContainers = 64;
    const int MaxSlotsPerContainer = 1000;
    const int MaxItemsPerSection = 5000;
    const int MaxKeyLength = 128;
    const long LatestTimestamp = 4_102_444_800;
    const string UnusableItem = "Item entry without a usable item id or count";

    /// <summary>The source version recorded with an import: the verified layout, not the installed addon release.</summary>
    public string SchemaLabel => FormattableString.Invariant($"savedvariables-data-v{DataVersion}");

    public static Result<SyndicatorFile, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return Invalid($"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        if (parsed.Values!.GetValueOrDefault("SYNDICATOR_DATA") is not LuaTable root)
        {
            return Invalid("Choose Syndicator.lua from WTF/Account/<account>/SavedVariables. The file has no SYNDICATOR_DATA table.");
        }

        if (Integer(root, "Version") is not (1 or 2) || Field(root, "Characters") is not LuaTable characters)
        {
            return Invalid("Unsupported Syndicator data layout. Expected SYNDICATOR_DATA Version 1 or 2 with a Characters table.");
        }

        if (PinnedLayouts.Refusal(parsed.Values!, "syndicator") is { } drift) return drift;

        if (characters.Entries.Count > MaxCharacterEntries)
        {
            return Invalid("Syndicator contains more character records than this adapter can safely process.");
        }

        var skipped = new SkipCounter();
        var read = new List<SyndicatorCharacter>();
        try
        {
            foreach (var (key, value) in Fields(characters).OrderBy(pair => (pair.Key as LuaString)?.Value, StringComparer.Ordinal))
            {
                if (key is not LuaString { Value: { Length: > 0 and <= MaxKeyLength } name } || value is not LuaTable fields)
                {
                    skipped.Add("Character entry without a usable key");
                    continue;
                }

                var character = ReadCharacter(name, fields, skipped);
                if (character is null) skipped.Add("Character without any importable inventory");
                else read.Add(character);
            }
        }
        catch (InvalidSavedVariablesException invalid)
        {
            return Invalid(invalid.Message);
        }

        if (read.Count > MaxCharacters)
        {
            return Invalid($"Syndicator contains more than {MaxCharacters} characters with inventory, which is more than can be imported.");
        }

        skipped.Add("Guild bank (no guild bank container in Forever Atlas yet; guild names are not read)", Count(root, "Guilds"));
        skipped.Add("Account-wide bank (not a character container)", WarbandTabs(root));

        string[] warnings =
        [
            "Syndicator does not record when it saw a container, so imported sections are partial and have no observation time. They fill containers nothing is known about and are refreshed by a later Syndicator import; any dated observation from the Forever Atlas addon or Alts Forever replaces them, and they never replace a dated one.",
            "Syndicator mail can include items it predicted from mail sent between your characters or from auction buyouts, not only items seen in the mailbox.",
            "A bank Syndicator never saw, an empty mailbox, an empty auction list and zero money are not imported: the file cannot tell a container that was never opened from an empty one."
        ];
        return new SyndicatorFile((int)Integer(root, "Version")!.Value, Hash(content), read, skipped.ToList(), warnings);
    }

    static SyndicatorCharacter? ReadCharacter(string key, LuaTable fields, SkipCounter skipped)
    {
        var details = Field(fields, "details") as LuaTable;
        var bags = Slots(Containers(fields, "bags"), "bags", skipped);
        var bank = Slots(Containers(fields, "bank").Concat(Containers(fields, "bankTabs").Select(TabSlots)), "bank", skipped);
        var mail = Listed(fields, "mail", skipped).Select((item, index) => item.At(FormattableString.Invariant($"syndicator:mail:{index + 1}"))).ToArray();
        var auctions = Listed(fields, "auctions", skipped)
            .Select(item => new ObservedAuctionListing(item.ItemId, item.Quantity, item.AuctionId, null, item.ExpiresAt)).ToArray();
        var money = Integer(fields, "money");

        var currencies = Currencies(fields, skipped);
        skipped.Add("Equipped item (not read by this adapter)", NonEmpty(fields, "equipped"));

        var sections = new ExportedSections(
            Bags: bags is null ? null : new ExportedInventory(SectionCompleteness.Partial, null, bags),
            Bank: bank is null ? null : new ExportedInventory(SectionCompleteness.Partial, null, bank),
            // An unobserved amount and an observed zero look the same in a partial section, so zero is left unknown.
            Currency: money is > 0 || currencies.Length > 0
                ? new ExportedCurrency(SectionCompleteness.Partial, null, money is > 0 ? new Copper(money.Value) : null, currencies.Length > 0 ? currencies : null)
                : null,
            Mail: mail.Length == 0 ? null : new ExportedInventory(SectionCompleteness.Partial, null, mail),
            Auctions: auctions.Length == 0 ? null : new ExportedAuctions(SectionCompleteness.Partial, null, auctions),
            CurrencyBalances: currencies.Length == 0 ? null : new(SectionCompleteness.Partial, null, [.. currencies.Select(ObservedCurrencyBalance.FromLegacy)]));
        if (sections is { Bags: null, Bank: null, Mail: null, Auctions: null, Currency: null }) return null;

        return new(key, Label(details, "character") ?? key, Label(details, "realm"), Label(details, "className"),
            Text(details, "faction") is "Alliance" or "Horde" ? Text(details, "faction") : null, sections);
    }

    // bags[bagIndex][slot] and bank[bagIndex][slot]; bankTabs[tabIndex].slots[slot]. An empty slot is an empty table.
    static ObservedItem[]? Slots(IEnumerable<LuaTable?> containers, string container, SkipCounter skipped)
    {
        var slots = containers.SelectMany((table, index) => SlotsOf(table, index + 1)).ToArray();
        var filled = slots.Where(slot => slot.Entry.Entries.Count > 0).ToArray();
        var items = filled.Where(slot => Item(slot.Entry) is not null)
            .Select(slot => Item(slot.Entry)!.At(FormattableString.Invariant($"syndicator:{container}:{slot.Container}:{slot.Slot}"))).ToArray();
        skipped.Add(UnusableItem, filled.Length - items.Length);
        if (items.Length > MaxItemsPerSection) throw new InvalidSavedVariablesException("A Syndicator section exceeds the supported size.");
        // No slot at all means the container was never scanned, which is not the same as empty.
        return slots.Length == 0 ? null : items;
    }

    static IEnumerable<(int Container, int Slot, LuaTable Entry)> SlotsOf(LuaTable? table, int container)
    {
        if (table is null) return [];
        if (table.Entries.Count > MaxSlotsPerContainer) throw new InvalidSavedVariablesException("A Syndicator container exceeds the supported size.");
        return Fields(table).Where(pair => PositiveInt(pair.Key) is not null && pair.Value is LuaTable)
            .Select(pair => (container, PositiveInt(pair.Key)!.Value, (LuaTable)pair.Value))
            .OrderBy(slot => slot.Item2).ToArray();
    }

    // currencies[currencyID] = quantity. Syndicator stores no currency names, so none is given; zero balances are not imported.
    static ObservedCurrency[] Currencies(LuaTable fields, SkipCounter skipped)
    {
        if (Field(fields, "currencies") is not LuaTable table) return [];
        if (table.Entries.Count > MaxItemsPerSection) throw new InvalidSavedVariablesException("A Syndicator section exceeds the supported size.");
        var read = new List<ObservedCurrency>();
        foreach (var (key, value) in Fields(table).OrderBy(pair => PositiveInt(pair.Key) ?? int.MaxValue))
        {
            if (PositiveInt(key) is { } id && value is LuaNumber { Integer: > 0 } quantity) read.Add(new(id, null, quantity.Integer!.Value));
            else skipped.Add("Currency entry without a positive id and quantity");
        }

        return [.. read];
    }

    static LuaTable? TabSlots(LuaTable? tab) => Field(tab, "slots") as LuaTable;

    static IEnumerable<LuaTable?> Containers(LuaTable fields, string key)
    {
        if (Field(fields, key) is not LuaTable table) return [];
        if (table.Entries.Count > MaxContainers) throw new InvalidSavedVariablesException("A Syndicator character has more containers than supported.");
        return Fields(table).Where(pair => PositiveInt(pair.Key) is not null)
            .OrderBy(pair => PositiveInt(pair.Key)).Select(pair => pair.Value as LuaTable).ToArray();
    }

    // mail and auctions are flat lists of item entries.
    static SyndicatorItem[] Listed(LuaTable fields, string key, SkipCounter skipped)
    {
        if (Field(fields, key) is not LuaTable table) return [];
        if (table.Entries.Count > MaxItemsPerSection) throw new InvalidSavedVariablesException("A Syndicator section exceeds the supported size.");
        var items = new List<SyndicatorItem>();
        foreach (var value in Fields(table).Where(pair => PositiveInt(pair.Key) is not null).OrderBy(pair => PositiveInt(pair.Key)).Select(pair => pair.Value))
        {
            if (value is LuaTable entry && Item(entry) is { } item) items.Add(item);
            else skipped.Add(UnusableItem);
        }

        return [.. items];
    }

    static SyndicatorItem? Item(LuaTable entry) =>
        PositiveInt(Field(entry, "itemID")) is { } itemId && PositiveInt(Field(entry, "itemCount")) is { } quantity
            ? new SyndicatorItem(itemId, quantity, Integer(entry, "auctionID") is > 0 ? Integer(entry, "auctionID") : null,
                Integer(entry, "expirationTime") is > 0 and <= LatestTimestamp ? DateTimeOffset.FromUnixTimeSeconds(Integer(entry, "expirationTime")!.Value) : null)
            : null;

    static int WarbandTabs(LuaTable root) => Field(root, "Warband") is LuaTable warband
        ? Fields(warband).Values.OfType<LuaTable>().Sum(entry => Field(entry, "bank") is LuaTable bank
            ? Fields(bank).Values.OfType<LuaTable>().Count(tab => TabSlots(tab) is { } slots && NonEmpty(slots) > 0) : 0)
        : 0;

    static int Count(LuaTable table, string key) => Field(table, key) is LuaTable entries ? Fields(entries).Count : 0;
    static int NonEmpty(LuaTable table, string key) => Field(table, key) is LuaTable entries ? NonEmpty(entries) : 0;
    static int NonEmpty(LuaTable table) => Fields(table).Values.Count(value => value is LuaTable { Entries.Count: > 0 });

    static Dictionary<LuaValue, LuaValue> Fields(LuaTable table)
    {
        var fields = new Dictionary<LuaValue, LuaValue>();
        foreach (var (key, value) in table.Entries)
        {
            if (value is LuaNil) fields.Remove(key);
            else fields[key] = value;
        }
        return fields;
    }

    static LuaValue? Field(LuaTable? table, string key) => table is not null && table.TryGetField(key, out var value) ? value : null;
    static string? Text(LuaTable? table, string key) => Field(table, key) is LuaString { Value: var value } && !string.IsNullOrWhiteSpace(value) ? value : null;
    static string? Label(LuaTable? table, string key) => Text(table, key) is { Length: <= MaxKeyLength } value ? value : null;
    static long? Integer(LuaTable table, string key) => (Field(table, key) as LuaNumber)?.Integer;
    static int? PositiveInt(LuaValue? value) => value is LuaNumber { Integer: > 0 and <= int.MaxValue } number ? (int)number.Integer!.Value : null;
    internal static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    static ValidationResult Invalid(string message) => ValidationResult.Error(message, ["Content"]);

    sealed record SyndicatorItem(int ItemId, int Quantity, long? AuctionId, DateTimeOffset? ExpiresAt)
    {
        internal ObservedItem At(string location) => new(ItemId, location, Quantity);
    }

    sealed class SkipCounter
    {
        readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        internal void Add(string reason, int count = 1)
        {
            if (count > 0) _counts[reason] = _counts.GetValueOrDefault(reason) + count;
        }

        internal List<SyndicatorSkipped> ToList() =>
            [.. _counts.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => new SyndicatorSkipped(pair.Key, pair.Value))];
    }
}

/// <summary>
/// One Syndicator character. <paramref name="Key"/>, <paramref name="Name"/> and <paramref name="RealmLabel"/> are shown so the
/// importer can choose the matching Forever Atlas character; they are never turned into a region or ruleset.
/// </summary>
public sealed record SyndicatorCharacter(string Key, string Name, string? RealmLabel, string? Class, string? Faction, ExportedSections Sections);

public sealed record SyndicatorSkipped(string Reason, int Count);
