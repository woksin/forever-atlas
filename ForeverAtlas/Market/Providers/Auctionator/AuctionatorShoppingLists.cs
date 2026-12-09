using System.Globalization;
using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Market.Providers.Auctionator;

internal sealed record AuctionatorShoppingList(string Name, string[] Entries);

/// <summary>Reads the player's own lists, not prices, searches in the AH or the addon's transient history.</summary>
internal static class AuctionatorShoppingLists
{
    internal const int MaxExportBytes = 256 * 1024;
    internal const int MaxLists = 32;
    internal const int MaxItems = 500;
    const int MaxNameLength = 120;
    const int MaxEntryLength = 512;

    internal static AuctionatorShoppingList[] FromSavedVariables(string content)
    {
        var variables = LuaDataParser.Parse(content, LuaParseLimits.Default).Values ??
            throw new InvalidDataException("The Auctionator file is not bounded literal SavedVariables data.");
        var lists = new List<AuctionatorShoppingList>();
        if (variables.GetValueOrDefault("AUCTIONATOR_SHOPPING_LISTS") is LuaTable shopping)
            AddLists(lists, shopping, "items", group => Field(group, "isTemporary") is not LuaBoolean { Value: true });
        if (variables.GetValueOrDefault("AUCTIONATOR_SELLING_GROUPS") is LuaTable selling &&
            (Field(selling, "CustomGroups") ?? Field(selling, "CustomSections")) is LuaTable groups)
            AddLists(lists, groups, "list", group => Field(group, "type") is LuaNumber { Integer: 1 });
        return ValidateCount(lists);
    }

    internal static AuctionatorShoppingList[] FromExport(string content)
    {
        RequireBoundedExport(content);
        using var reader = new StringReader(content);
        var lists = new List<AuctionatorShoppingList>();
        var remaining = MaxItems;
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var fields = line.Split('^', remaining + 2);
            if (lists.Count >= MaxLists || fields.Length > remaining + 1) throw LimitExceeded();
            if (!ValidText(fields[0], MaxNameLength) || fields.Skip(1).Any(entry => !ValidText(entry, MaxEntryLength)))
                throw new InvalidDataException("The Auctionator export contains a missing or invalid list name or entry.");
            lists.Add(new(fields[0].Trim(), fields[1..]));
            remaining -= fields.Length - 1;
        }
        return ValidateCount(lists);
    }

    internal static string ToExport(AuctionatorShoppingList[] lists)
    {
        if (lists.Any(list => list.Name.Contains('^') || list.Entries.Any(entry => entry.Contains('^'))))
            throw new InvalidDataException("A list contains the export separator. Choose the SavedVariables file in Forever Atlas instead.");
        var content = string.Join('\n', lists.Select(list => string.Join('^', list.Entries.Prepend(list.Name))));
        RequireBoundedExport(content);
        return content;
    }

    /// <summary>Split Auctionator 357's advanced term. Filters are not item identities.</summary>
    internal static (string Term, bool IdentifiesItem, int? Quantity) ReadEntry(string entry)
    {
        var fields = entry.Split(';', 15);
        var term = Unquote(fields[0].Trim());
        var identifiesItem = fields.Length <= 14 && !HasFilters(fields) && term.Length > 0 && !term.Contains('"');
        return (term, identifiesItem, fields.Length == 14 ? ReadQuantity(fields[13]) : null);
    }

    static string Unquote(string term) => term.Length >= 2 && term[0] == '"' && term[^1] == '"' ? term[1..^1].Trim() : term;

    static bool HasFilters(string[] fields) => fields.Skip(1).Take(12)
        .Select((value, index) => (value, index))
        .Any(filter => filter.value.Length != 0 && (filter.index != 10 || filter.value != "#"));

    static int? ReadQuantity(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed is > 0 and <= 1_000_000 ? parsed : null;

    static void AddLists(List<AuctionatorShoppingList> lists, LuaTable source, string entriesField, Func<LuaTable, bool> include)
    {
        var indices = new HashSet<long>();
        var remaining = MaxItems - lists.Sum(known => known.Entries.Length);
        foreach (var (key, value) in source.Entries)
        {
            if (key is not LuaNumber { Integer: > 0 } index) continue;
            if (!indices.Add(index.Integer!.Value)) throw new InvalidDataException("The Auctionator file contains a duplicate list index.");
            if (value is not LuaTable list || !include(list)) continue;
            if (lists.Count == MaxLists) throw LimitExceeded();
            var parsed = ReadSavedList(list, entriesField, remaining);
            lists.Add(parsed);
            remaining -= parsed.Entries.Length;
        }
    }

    static AuctionatorShoppingList ReadSavedList(LuaTable list, string entriesField, int remaining)
    {
        if (Field(list, entriesField) is not LuaTable entries)
            throw new InvalidDataException("The Auctionator file contains an invalid list.");
        if (entries.Entries.Count > remaining) throw LimitExceeded();
        if (entries.Entries.Select(entry => entry.Key).Distinct().Count() != entries.Entries.Count)
            throw new InvalidDataException("The Auctionator file contains a duplicate item index.");
        if (Field(list, "name") is not LuaString name || !ValidText(name.Value, MaxNameLength))
            throw new InvalidDataException("The Auctionator file contains an invalid list name.");
        return new(name.Value.Trim(), [.. entries.Entries.Select(ReadSavedEntry)]);
    }

    static string ReadSavedEntry(KeyValuePair<LuaValue, LuaValue> entry) => entry switch
    {
        { Key: LuaNumber { Integer: > 0 }, Value: LuaString text } when ValidText(text.Value, MaxEntryLength) => text.Value,
        { Key: LuaNumber { Integer: > 0 }, Value: LuaNumber { Integer: > 0 and <= int.MaxValue } id } =>
            id.Integer!.Value.ToString(CultureInfo.InvariantCulture),
        _ => throw new InvalidDataException("The Auctionator file contains an invalid list entry.")
    };

    static LuaValue? Field(LuaTable table, string name) => table.TryGetField(name, out var value) ? value : null;

    static bool ValidText(string text, int limit) => text.Length <= limit && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);

    static void RequireBoundedExport(string content)
    {
        if (content.Length > MaxExportBytes || Encoding.UTF8.GetByteCount(content) > MaxExportBytes) throw LimitExceeded();
    }

    static AuctionatorShoppingList[] ValidateCount(List<AuctionatorShoppingList> lists) => lists.Any(list => list.Entries.Length > 0)
        ? [.. lists] : throw new InvalidDataException("No Auctionator list entries were found.");

    static InvalidDataException LimitExceeded() => new("The Auctionator lists exceed an import limit.");
}
