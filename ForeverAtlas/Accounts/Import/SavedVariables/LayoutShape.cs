namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>A contract path with wildcard map keys, never a path or value from the selected file.</summary>
public record LayoutDifference(string Path, string Expected, string Actual);

sealed class LayoutShape(string path, LuaValue? value, List<LayoutDifference> differences)
{
    internal static LayoutShape Root(string name, IReadOnlyDictionary<string, LuaValue> values, List<LayoutDifference> differences) =>
        new(name, values.GetValueOrDefault(name), differences);

    internal LayoutShape Field(string field) => new($"{path}.{field}", value is LuaTable table && table.TryGetField(field, out var child) ? child : null, differences);
    internal bool IsMissing => value is null or LuaNil;

    internal void Text(bool optional = false) => Check("string", value is LuaString, optional);
    internal void Integer(bool optional = false) => Check("integer", value is LuaNumber { Integer: not null }, optional);
    internal void Number(bool optional = false) => Check("number", value is LuaNumber, optional);
    internal void Boolean(bool optional = false) => Check("boolean", value is LuaBoolean, optional);
    internal void Version(Func<LuaValue?, bool> supported, bool optional = false) =>
        Check("supportedVersion", supported(value), optional, value is LuaNumber or LuaTable ? "unsupportedVersion" : null);
    internal void BagSyncItem() => Check("pinnedFormat", BagSyncFile.HasItemShape(value), actual: value is LuaString ? "differentShape" : null);

    internal void EncodedRow(Func<string, bool> matches) => Check("pinnedFormat", value is LuaString text && matches(text.Value),
        actual: value is LuaString ? "differentShape" : null);
    internal void CollectionMarker() => Check("collectionMarker", value is LuaBoolean or LuaNumber { Integer: 1 or 2 });
    internal void LiteralFormat(string format) => EncodedRow(text => text == format);

    internal void PackedAuctioneer()
    {
        Text();
        if (value is not LuaString rope) return;
        var rows = LuaDataParser.ParseReturnedTable(rope.Value, Market.Providers.SavedPrices.AuctioneerScanProvider.RopeLimits);
        Check("tableRows", rows is not null, actual: "differentShape");
        if (rows is null) return;
        new LayoutShape(path, rows, differences).Rows(listing => listing.Table(row =>
        {
            foreach (var slot in new[] { 8L, 11L, 17L, 21L, 23L }) row.Index(slot).Integer();
        }), "integer");
    }

    LayoutShape Index(long index) => new($"{path}[{index}]", value is LuaTable table
        ? table.Entries.Reverse().FirstOrDefault(entry => entry.Key == new LuaNumber(index)).Value : null, differences);

    internal void StringOrZero() => Check("stringOrZero", value is LuaString or LuaNumber { Integer: 0 });
    internal void Table(Action<LayoutShape>? describe = null, bool optional = false)
    {
        Check("table", value is LuaTable, optional);
        if (value is LuaTable) describe?.Invoke(this);
    }

    internal void Rows(Action<LayoutShape> describe, string? keyType = null, bool optional = false,
        Func<LuaValue, bool>? useKey = null)
    {
        Table(optional: optional);
        if (value is not LuaTable table) return;
        foreach (var (key, row) in table.Entries.Reverse().DistinctBy(entry => entry.Key))
        {
            if (row is LuaNil || useKey?.Invoke(key) == false) continue;
            if (keyType is not null && TypeOf(key) != keyType)
                new LayoutShape($"{path}[*] key", key, differences).Check(keyType, false);
            else
                describe(new($"{path}[*]", row, differences));
        }
    }

    internal bool Is(LuaValue expected) => value == expected;
    internal bool IsEmptyTable => value is LuaTable { Entries.Count: 0 };

    internal void EitherField(string[] fields, string expected)
    {
        if (fields.All(field => Field(field).IsMissing)) Add(new($"{path}.({string.Join('|', fields)})", expected, "missing"), differences);
    }

    internal void Check(string expected, bool matches, bool optional = false, string? actual = null)
    {
        if (!matches && !(optional && IsMissing)) Add(new(path, expected, actual ?? TypeOf(value)), differences);
    }

    internal static void Add(LayoutDifference difference, List<LayoutDifference> differences)
    {
        if (differences.Count < 24 && !differences.Contains(difference)) differences.Add(difference);
    }

    internal static string TypeOf(LuaValue? value) => value switch
    {
        null or LuaNil => "missing",
        LuaNumber { Integer: not null } => "integer",
        LuaNumber => "number",
        LuaBoolean => "boolean",
        LuaString => "string",
        LuaTable => "table",
        _ => "differentShape"
    };
}
