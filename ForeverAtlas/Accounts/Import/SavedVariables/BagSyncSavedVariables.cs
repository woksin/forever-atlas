using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Validation;
using Cratis.Monads;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>
/// A BagSync <c>BagSyncDB</c> SavedVariables file read into inventory sections per BagSync character.
/// The layout was read from the public BagSync repository at a pinned commit (see docs/integrations/bagsync.md); our parser is our own.
/// BagSync records a time only for its own-auction scan, so every other section is partial and has no observed-at.
/// </summary>
/// <param name="DatabaseGeneration">The file's own <c>BagSyncDB["forceDBReset§"]</c>.</param>
/// <param name="ContentHash">Hash of the file content, used to tell batches apart. Not the content itself.</param>
/// <remarks>
/// Verified layout: <c>BagSyncDB[realm][unit]</c> with <c>bag[bagId] = { item, … }</c>, <c>bank[bagId] = { item, … }</c>,
/// <c>mailbox = { item, … }</c>, <c>auction = { bag = { item, … }, count, lastscan }</c>,
/// <c>currency[id] = { name, header, count, icon }</c> and <c>money</c>. An item is the string
/// <c>"itemID"</c>, <c>"itemID;count"</c> or <c>"itemID;count;key=value|key=value"</c>. Keys marked <c>§</c> are settings and
/// keys marked <c>©</c> are guilds.
/// </remarks>
/// <param name="Characters">Characters with at least one importable section, in key order.</param>
/// <param name="Skipped">What was left out, by reason, with counts.</param>
/// <param name="Warnings">Notes about the file.</param>
public sealed record BagSyncFile(
    int DatabaseGeneration,
    string ContentHash,
    IReadOnlyList<BagSyncCharacter> Characters,
    IReadOnlyList<BagSyncSkipped> Skipped,
    IReadOnlyList<string> Warnings)
{
    public const string Source = "bagsync";
    public const int MaxCharacters = 200;
    public const int MaxKeyLength = 128;
    const int SupportedGeneration = 3;
    const string GenerationKey = "forceDBReset§";
    const string AccountBankKey = "warband§";
    const char SettingsMark = '§';
    const char GuildMark = '©';
    const string KeySeparator = " - ";
    const int MaxNameLength = 60;
    const int MaxRealms = 200;
    const int MaxCharacterEntries = 1000;
    const int MaxContainers = 64;
    const int MaxItemsPerSection = 5000;
    const long EarliestTimestamp = 1_100_000_000;
    const long LatestTimestamp = 4_102_444_800;
    static readonly TimeSpan _clockTolerance = TimeSpan.FromDays(1);
    const string UnusableItem = "Item entry without a usable item id or count (battle pets are stored under an invented id)";
    const string TooLarge = "A BagSync section exceeds the supported size.";

    /// <summary>The source version recorded with an import: the verified layout, not the installed addon release.</summary>
    public string SchemaLabel => FormattableString.Invariant($"savedvariables-db-generation-{DatabaseGeneration}");

    /// <summary>
    /// Reads the file. <paramref name="now"/> only decides whether the stored auction scan time is believable:
    /// a scan time in the future is not used as an observation time.
    /// </summary>
    public static Result<BagSyncFile, ValidationResult> Parse(string content, DateTimeOffset now)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return Invalid($"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        if (parsed.Values!.GetValueOrDefault("BagSyncDB") is not LuaTable root)
        {
            return Invalid("Choose BagSync.lua from WTF/Account/<account>/SavedVariables. The file has no BagSyncDB table.");
        }

        if (Integer(root, GenerationKey) is not SupportedGeneration)
        {
            return Invalid("Unsupported BagSync data layout. Expected a BagSyncDB written by a BagSync release with database generation 3 (forceDBReset§ = 3).");
        }

        if (PinnedLayouts.Refusal(parsed.Values!, "bagsync") is { } drift) return drift;

        var realms = Fields(root).Where(pair => pair.Key is LuaString { Value: var key } && !key.Contains(SettingsMark) && pair.Value is LuaTable)
            .Select(pair => (Realm: ((LuaString)pair.Key).Value, Units: Fields((LuaTable)pair.Value)))
            .OrderBy(realm => realm.Realm, StringComparer.Ordinal).ToArray();
        if (realms.Length > MaxRealms || realms.Sum(realm => (long)realm.Units.Count) > MaxCharacterEntries)
        {
            return Invalid("BagSync contains more character records than this adapter can safely process.");
        }

        var skipped = new SkipCounter();
        var read = new List<BagSyncCharacter>();
        try
        {
            foreach (var (realm, units) in realms)
            {
                read.AddRange(units.OrderBy(pair => (pair.Key as LuaString)?.Value, StringComparer.Ordinal)
                    .Select(unit => ReadUnit(realm, unit.Key, unit.Value, now, skipped)).OfType<BagSyncCharacter>());
            }
        }
        catch (InvalidSavedVariablesException invalid)
        {
            return Invalid(invalid.Message);
        }

        if (read.Count > MaxCharacters)
        {
            return Invalid($"BagSync contains more than {MaxCharacters} characters with inventory, which is more than can be imported.");
        }

        skipped.Add("Account-wide bank (not a character container)", Field(root, AccountBankKey) is LuaTable { Entries.Count: > 0 } ? 1 : 0);

        string[] warnings =
        [
            "BagSync does not record when it saw bags, bank, mail, money or currencies, so those sections are partial and have no observation time. They fill containers nothing is known about and are refreshed by a later BagSync import; any dated observation from the Forever Atlas addon or Alts Forever replaces them, and they never replace a dated one.",
            "Own auctions carry the time of BagSync's last auction house scan. They replace an older auction observation and are replaced by a newer one. BagSync removes sold, cancelled and expired auctions from the list after the scan without changing that time.",
            "BagSync mail can include items it predicted from mail sent between your characters or from ended auctions, not only items seen in the mailbox.",
            "A bank BagSync never saw, an empty mailbox, an auction list that was never scanned and zero money are not imported: the file cannot tell a container that was never opened from an empty one."
        ];
        return new BagSyncFile(SupportedGeneration, Hash(content), read, skipped.ToList(), warnings);
    }

    static BagSyncCharacter? ReadUnit(string realm, LuaValue key, LuaValue value, DateTimeOffset now, SkipCounter skipped)
    {
        if (key is LuaString { Value: var guild } && guild.Contains(GuildMark))
        {
            skipped.Add("Guild bank (no guild bank container in Forever Atlas yet; guild names are not read)");
            return null;
        }

        if (key is not LuaString { Value: { Length: > 0 and <= MaxNameLength } name } || realm.Length is 0 or > MaxNameLength || value is not LuaTable fields)
        {
            skipped.Add("Character entry without a usable key");
            return null;
        }

        var character = ReadCharacter(name, realm, fields, now, skipped);
        if (character is null) skipped.Add("Character without any importable inventory");
        return character;
    }

    static BagSyncCharacter? ReadCharacter(string name, string realm, LuaTable fields, DateTimeOffset now, SkipCounter skipped)
    {
        var bags = Stacks(fields, "bag", "bags", skipped);
        var bank = Stacks(fields, "bank", "bank", skipped);
        var mailbox = Listed(Field(fields, "mailbox") as LuaTable, skipped);
        var mail = mailbox.Select((item, index) => item.At(FormattableString.Invariant($"bagsync:mail:{index + 1}"))).ToArray();
        var auctions = Auctions(Field(fields, "auction") as LuaTable, now, skipped);
        var money = Integer(fields, "money");
        var currencies = Currencies(fields, skipped);

        skipped.Add("Equipped item (BagSync stores no equipment slot)", Entries(fields, "equip"));
        skipped.Add("Equipped bag (not a container item in Forever Atlas)", Nested(fields, "equipbags"));
        skipped.Add("Reagent bank item (no such container in Forever Atlas)", Nested(fields, "reagents"));
        skipped.Add("Void storage item (no such container in Forever Atlas)", Entries(fields, "void"));

        var sections = new ExportedSections(
            Bags: bags is null ? null : new ExportedInventory(SectionCompleteness.Partial, null, bags),
            Bank: bank is null ? null : new ExportedInventory(SectionCompleteness.Partial, null, bank),
            // An unobserved amount and an observed zero look the same in a partial section, so zero is left unknown.
            Currency: money is > 0 || currencies.Length > 0
                ? new ExportedCurrency(SectionCompleteness.Partial, null, money is > 0 ? new Copper(money.Value) : null, currencies.Length > 0 ? currencies : null)
                : null,
            Mail: mail.Length == 0 ? null : new ExportedInventory(SectionCompleteness.Partial, null, mail, MailExpiries(mailbox, skipped)),
            Auctions: auctions,
            CurrencyBalances: currencies.Length == 0 ? null : new(SectionCompleteness.Partial, null, [.. currencies.Select(ObservedCurrencyBalance.FromLegacy)]));
        if (sections is { Bags: null, Bank: null, Mail: null, Auctions: null, Currency: null }) return null;

        return new(string.Concat(name, KeySeparator, realm), name, realm, Label(fields, "class"),
            Text(fields, "faction") is "Alliance" or "Horde" ? Text(fields, "faction") : null, sections);
    }

    // bag[bagId] and bank[bagId] are lists of the items in that bag, without slot numbers. Bag ids can be zero or negative.
    static ObservedItem[]? Stacks(LuaTable fields, string key, string container, SkipCounter skipped)
    {
        if (Field(fields, key) is not LuaTable table) return null;
        if (table.Entries.Count > MaxContainers) throw new InvalidSavedVariablesException("A BagSync character has more containers than supported.");
        var containers = Fields(table).Where(pair => pair.Key is LuaNumber { Integer: not null } && pair.Value is LuaTable)
            .Select(pair => (Id: ((LuaNumber)pair.Key).Integer!.Value, Items: (LuaTable)pair.Value)).OrderBy(bag => bag.Id).ToArray();
        var items = containers.SelectMany(bag => Listed(bag.Items, skipped)
            .Select((item, index) => item.At(FormattableString.Invariant($"bagsync:{container}:{bag.Id}:{index + 1}")))).ToArray();
        if (items.Length > MaxItemsPerSection) throw new InvalidSavedVariablesException(TooLarge);
        // No bag at all means the container was never scanned, which is not the same as empty.
        return containers.Length == 0 ? null : items;
    }

    static ObservedMailExpiry[]? MailExpiries(BagSyncItem[] mailbox, SkipCounter skipped)
    {
        // Each row is one attachment, not necessarily a distinct mail. Equal expiries do not identify a mail.
        var expiries = mailbox.Select(item => item.MailExpiresAt).Where(expiry => expiry.HasValue).Order().ToArray();
        skipped.Add("Mail expiry beyond the supported row count", expiries.Length - MailExpiry.MaximumRows);
        return expiries.Length == 0 ? null :
            [.. expiries.Take(MailExpiry.MaximumRows).Select(expiry => new ObservedMailExpiry(expiry, 1, null, false, null))];
    }

    // auction = { bag = { item, … }, count, lastscan }. lastscan is the time of the last own-auction scan, the only observation time BagSync stores.
    static ExportedAuctions? Auctions(LuaTable? auction, DateTimeOffset now, SkipCounter skipped)
    {
        if (auction is null) return null;
        var listings = Listed(Field(auction, "bag") as LuaTable, skipped)
            .Select(item => new ObservedAuctionListing(item.ItemId, item.Quantity, item.AuctionId, null, item.AuctionExpiresAt)).ToArray();
        DateTimeOffset? scannedAt = Integer(auction, "lastscan") is { } seconds && seconds is >= EarliestTimestamp and <= LatestTimestamp &&
            DateTimeOffset.FromUnixTimeSeconds(seconds) <= now + _clockTolerance ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
        if (scannedAt is null && Field(auction, "lastscan") is not null) skipped.Add("Auction scan time outside the believable range (auctions imported without a time)");
        // A scanned, empty list is a dated observation of no listings. Without a believable scan time an empty list says nothing.
        return scannedAt is null && listings.Length == 0 ? null : new ExportedAuctions(SectionCompleteness.Partial, scannedAt, listings);
    }

    // currency[currencyID] = { name, header, count, icon }. Zero balances are not imported.
    static ObservedCurrency[] Currencies(LuaTable fields, SkipCounter skipped)
    {
        if (Field(fields, "currency") is not LuaTable table) return [];
        if (table.Entries.Count > MaxItemsPerSection) throw new InvalidSavedVariablesException(TooLarge);
        var read = new List<ObservedCurrency>();
        foreach (var (key, value) in Fields(table).OrderBy(pair => PositiveInt(pair.Key) ?? int.MaxValue))
        {
            if (PositiveInt(key) is { } id && value is LuaTable entry && Integer(entry, "count") is { } quantity && quantity > 0) read.Add(new(id, Label(entry, "name"), quantity));
            else skipped.Add("Currency entry without a positive id and quantity");
        }

        return [.. read];
    }

    static BagSyncItem[] Listed(LuaTable? table, SkipCounter skipped)
    {
        if (table is null) return [];
        if (table.Entries.Count > MaxItemsPerSection) throw new InvalidSavedVariablesException(TooLarge);
        var items = new List<BagSyncItem>();
        foreach (var value in Fields(table).Where(pair => PositiveInt(pair.Key) is not null).OrderBy(pair => PositiveInt(pair.Key)).Select(pair => pair.Value))
        {
            if (Item(value) is { } item) items.Add(item);
            else skipped.Add(UnusableItem);
        }

        return [.. items];
    }

    internal static bool HasItemShape(LuaValue? value)
    {
        if (value is LuaNumber { Integer: not null }) return true;
        if (value is not LuaString text) return false;
        var parts = text.Value.Split(';', 3);
        return int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out _) &&
            (parts.Length == 1 || int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _));
    }

    // "itemID", "itemID;count" or "itemID;count;key=value|key=value". A missing count is one.
    static BagSyncItem? Item(LuaValue value)
    {
        var text = value switch
        {
            LuaString { Value: var stored } => stored,
            LuaNumber { Integer: { } number } => number.ToString(CultureInfo.InvariantCulture),
            _ => null
        };
        if (text is null) return null;

        var parts = text.Split(';', 3);
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var itemId) || itemId <= 0) return null;
        var quantity = 1;
        if (parts.Length > 1 && (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out quantity) || quantity <= 0)) return null;

        var options = Options(parts.Length > 2 ? parts[2] : string.Empty);
        return new(itemId, quantity,
            options.GetValueOrDefault("aid") is var auctionId and > 0 ? auctionId : (long?)null,
            ExpiryFromUnixSeconds(options.GetValueOrDefault("auction"), 1))
        {
            MailExpiresAt = ExpiryFromUnixSeconds(options.GetValueOrDefault("mailexp"), EarliestTimestamp)
        };
    }

    static DateTimeOffset? ExpiryFromUnixSeconds(long seconds, long minimum) =>
        seconds >= minimum && seconds <= LatestTimestamp ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    // "key=value|key=value" with whole-number values; anything else is ignored.
    static Dictionary<string, long> Options(string text)
    {
        var options = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var option in text.Split('|'))
        {
            var separator = option.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0 && long.TryParse(option.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                options[option[..separator]] = number;
            }
        }

        return options;
    }

    static int Entries(LuaTable fields, string key) => Field(fields, key) is LuaTable entries ? Fields(entries).Count : 0;
    static int Nested(LuaTable fields, string key) => Field(fields, key) is LuaTable entries
        ? Fields(entries).Values.OfType<LuaTable>().Sum(entry => Fields(entry).Count) : 0;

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

    static LuaValue? Field(LuaTable? table, string key) => table is not null && table.TryGetField(key, out var value) && value is not LuaNil ? value : null;
    static string? Text(LuaTable? table, string key) => Field(table, key) is LuaString { Value: var value } && !string.IsNullOrWhiteSpace(value) ? value : null;
    static string? Label(LuaTable? table, string key) => Text(table, key) is { Length: <= MaxKeyLength } value ? value : null;
    static long? Integer(LuaTable table, string key) => (Field(table, key) as LuaNumber)?.Integer;
    static int? PositiveInt(LuaValue? value) => value is LuaNumber { Integer: > 0 and <= int.MaxValue } number ? (int)number.Integer!.Value : null;
    internal static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    static ValidationResult Invalid(string message) => ValidationResult.Error(message, ["Content"]);

    sealed record BagSyncItem(int ItemId, int Quantity, long? AuctionId, DateTimeOffset? AuctionExpiresAt)
    {
        internal DateTimeOffset? MailExpiresAt { get; init; }

        internal ObservedItem At(string location) => new(ItemId, location, Quantity);
    }

    sealed class SkipCounter
    {
        readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

        internal void Add(string reason, int count = 1)
        {
            if (count > 0) _counts[reason] = _counts.GetValueOrDefault(reason) + count;
        }

        internal List<BagSyncSkipped> ToList() =>
            [.. _counts.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => new BagSyncSkipped(pair.Key, pair.Value))];
    }
}

/// <summary>
/// One BagSync character. <paramref name="Key"/>, <paramref name="Name"/> and <paramref name="RealmLabel"/> are shown so the
/// importer can choose the matching Forever Atlas character; they are never turned into a region or ruleset, even though
/// BagSync files Forever characters under a label such as "Forever PvE".
/// </summary>
public sealed record BagSyncCharacter(string Key, string Name, string? RealmLabel, string? Class, string? Faction, ExportedSections Sections);

public sealed record BagSyncSkipped(string Reason, int Count);
