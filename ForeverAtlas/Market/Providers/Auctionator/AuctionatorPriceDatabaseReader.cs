using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Market.Providers.Auctionator;

/// <summary>
/// Format detector for Auctionator's price database in a SavedVariables file. The layout it accepts is an assumption, not a pinned schema:
/// <c>AUCTIONATOR_PRICE_DATABASE[realm and faction key][item key] = { m = minimum buyout, h, l, a, ... }</c>.
/// It was not checked against the addon's source or a file written by a WoW Forever client. Anything outside that shape is rejected or
/// skipped and counted; no field is defaulted, converted or guessed.
/// </summary>
public static class AuctionatorPriceDatabaseReader
{
    public const string RootVariable = "AUCTIONATOR_PRICE_DATABASE";

    const string VersionKey = "__dbversion";
    const string MetadataPrefix = "__";
    const string MinBuyoutField = "m";

    // Far beyond any day count since a plausible epoch; a larger key is not a day index.
    const long MaxScanDay = 100_000;

    // A copy of the database per realm and faction; more than this is not a player's own file.
    const int MaxMarkets = 64;

    public static AuctionatorReadResult Read(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { Reason: LuaParseErrorReason.StringTooLong } tooLong)
        {
            return AuctionatorReadResult.Rejected(string.Create(
                CultureInfo.InvariantCulture,
                $"The file holds a text value longer than the bounded reader accepts (line {tooLong.Line}). An encoded or serialized price database is not decoded by this adapter."));
        }

        if (parsed.Error is { } error)
        {
            return AuctionatorReadResult.Rejected(string.Create(
                CultureInfo.InvariantCulture,
                $"The file is not literal SavedVariables data the bounded reader accepts (line {error.Line}, column {error.Column}: {error.Reason})."));
        }

        if (!parsed.Values!.TryGetValue(RootVariable, out var root))
        {
            return AuctionatorReadResult.Rejected($"The file has no {RootVariable} variable. Choose Auctionator.lua from the account's SavedVariables folder.");
        }

        if (root is LuaString)
        {
            return AuctionatorReadResult.Rejected($"{RootVariable} is stored as an encoded string. This adapter reads plain tables only and does not decode it.");
        }

        return root is LuaTable table
            ? ReadDatabase(table)
            : AuctionatorReadResult.Rejected($"{RootVariable} is not a table.");
    }

    static AuctionatorReadResult ReadDatabase(LuaTable root)
    {
        if (root.Entries.Any(entry => entry.Key is not LuaString))
        {
            return AuctionatorReadResult.Rejected($"{RootVariable} has a key that is not text. Expected realm and faction keys only.");
        }

        var entries = root.Entries.Select(entry => (Name: ((LuaString)entry.Key).Value, entry.Value)).ToArray();
        var versions = entries.Where(entry => entry.Name == VersionKey).Select(entry => entry.Value).ToArray();
        if (versions.Any(value => value is not LuaNumber { Integer: not null }))
        {
            return AuctionatorReadResult.Rejected($"{RootVariable}.{VersionKey} is not a whole number.");
        }

        var realms = entries.Where(entry => !entry.Name.StartsWith(MetadataPrefix, StringComparison.Ordinal)).ToArray();
        if (RealmKeysProblem(realms.Select(realm => realm.Name).ToArray()) is { } problem)
        {
            return AuctionatorReadResult.Rejected(problem);
        }

        var layouts = new DayLayoutsSeen();
        var markets = realms.Select(realm => ReadMarket(realm.Name, realm.Value, layouts)).ToArray();
        if (!Array.Exists(markets, market => market.IsReadable))
        {
            return AuctionatorReadResult.Rejected(
                $"No realm and faction key in {RootVariable} has the expected shape (item id to a table with a whole-number '{MinBuyoutField}'). First key: {markets[0].UnreadableReason}");
        }

        long? version = versions.Length == 0 ? null : ((LuaNumber)versions[^1]).Integer;
        var ignoredMetadata = entries.Length - realms.Length - versions.Length;
        return new(new(version, layouts.Label, markets, Warnings(version, ignoredMetadata)), null);
    }

    static string? RealmKeysProblem(string[] keys)
    {
        if (keys.Length == 0)
        {
            return $"{RootVariable} has no realm and faction keys. Scan the auction house in game, log out, then choose the file again.";
        }

        if (keys.Length > MaxMarkets)
        {
            return $"{RootVariable} has more than {MaxMarkets} realm and faction keys.";
        }

        return keys.Distinct(StringComparer.Ordinal).Count() != keys.Length
            ? $"{RootVariable} lists the same realm and faction key twice."
            : null;
    }

    static string[] Warnings(long? version, int ignoredMetadata)
    {
        var warnings = new List<string>();
        if (ignoredMetadata > 0)
        {
            warnings.Add($"Ignored {ignoredMetadata} unrecognized metadata key(s).");
        }

        if (version is null)
        {
            warnings.Add($"The file has no {VersionKey} marker, so the addon's database version is unknown.");
        }

        return [.. warnings];
    }

    static AuctionatorMarketTable ReadMarket(string key, LuaValue value, DayLayoutsSeen layouts)
    {
        if (value is LuaString)
        {
            return Unreadable(key, "Stored as an encoded string. This adapter reads plain tables only and does not decode it.");
        }

        if (value is not LuaTable table)
        {
            return Unreadable(key, "Not a table.");
        }

        var entries = table.Entries.Select(entry => (ItemId: ItemIdOf(entry.Key), entry.Value)).ToArray();
        var skipped = entries.Count(entry => entry.ItemId is null);
        var byItem = entries.Where(entry => entry.ItemId is not null).GroupBy(entry => entry.ItemId!.Value).ToArray();

        // The same item under two keys is ambiguous: neither is imported.
        var rows = byItem
            .Where(group => group.Count() == 1)
            .Select(group => ReadRow(group.Key, group.First().Value, layouts))
            .OfType<AuctionatorPriceRow>()
            .OrderBy(row => row.ItemId)
            .ToArray();
        var invalid = entries.Length - skipped - rows.Length;

        return rows.Length == 0
            ? Unreadable(key, $"No entry is an item id with a table holding a whole-number '{MinBuyoutField}'.") with { SkippedItemKeys = skipped, InvalidRows = invalid }
            : new(key, rows, skipped, invalid, null);
    }

    static AuctionatorPriceRow? ReadRow(int itemId, LuaValue entry, DayLayoutsSeen layouts)
    {
        if (entry is not LuaTable fields || !fields.TryGetField(MinBuyoutField, out var price))
        {
            return null;
        }

        return price is LuaNumber { Integer: { } copper } && copper > 0
            ? new(itemId, copper, NewestDay(fields, layouts))
            : null;
    }

    static long? NewestDay(LuaTable fields, DayLayoutsSeen layouts)
    {
        var named = fields.Entries
            .Where(field => field.Key is LuaString)
            .Select(field => (Name: ((LuaString)field.Key).Value, field.Value))
            .ToArray();
        var inTables = named
            .Where(field => field.Name is "h" or "l" or "a")
            .Select(field => field.Value)
            .OfType<LuaTable>()
            .SelectMany(history => history.Entries.Select(point => DayOf(point.Key)))
            .OfType<long>()
            .ToArray();
        var inKeys = named
            .Where(field => field.Name.Length > 1 && field.Name[0] == 'd')
            .Select(field => DayOf(field.Name[1..]))
            .OfType<long>()
            .ToArray();

        layouts.Tables |= inTables.Length > 0;
        layouts.Keys |= inKeys.Length > 0;
        long[] days = [.. inTables, .. inKeys];
        return days.Length == 0 ? null : days.Max();
    }

    static int? ItemIdOf(LuaValue key) => key switch
    {
        LuaNumber { Integer: { } id } when id is > 0 and <= int.MaxValue => (int)id,
        LuaString { Value: var text } when WholeNumber(text) is { } id && id <= int.MaxValue => (int)id,
        _ => null
    };

    static long? DayOf(LuaValue key) => key switch
    {
        LuaNumber { Integer: { } day } when day is > 0 and <= MaxScanDay => day,
        LuaString { Value: var text } => DayOf(text),
        _ => null
    };

    static long? DayOf(string text) => WholeNumber(text) is { } day && day <= MaxScanDay ? day : null;

    // Canonical positive decimal digits only: no sign, space, leading zero or fraction.
    static long? WholeNumber(string text) =>
        text.Length is > 0 and <= 10 && text[0] != '0' && text.All(char.IsAsciiDigit)
            ? long.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture)
            : null;

    static AuctionatorMarketTable Unreadable(string key, string reason) => new(key, [], 0, 0, reason);

    sealed class DayLayoutsSeen
    {
        internal bool Tables { get; set; }

        internal bool Keys { get; set; }

        internal string Label => (Tables, Keys) switch
        {
            (true, true) => AuctionatorDayLayouts.Mixed,
            (true, false) => AuctionatorDayLayouts.DayTables,
            (false, true) => AuctionatorDayLayouts.DayKeys,
            _ => AuctionatorDayLayouts.None
        };
    }
}
