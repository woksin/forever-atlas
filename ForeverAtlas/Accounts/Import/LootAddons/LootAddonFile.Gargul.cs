using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.LootAddons;

static partial class LootAddonFile
{
    static Matches GargulEntries(LuaTable root, LootAddonRoster roster)
    {
        var softRes = Field(root, "SoftRes") as LuaTable;
        var metadata = Field(softRes, "MetaData") as LuaTable;
        var recipients = Rows(Field(softRes, "SoftReserves")).ToLookup(row => roster.ReserveOwner(Text(row.Row, "name")), row => row.Row);
        var awards = GargulAwards(Field(root, "AwardHistory"), roster.QualifiedOwner, includeUnmatched: false)
            .Select(hit => new MatchedEntry(hit.Owner!, hit.Entry));
        return new(awards.Concat(GargulReserves(recipients, ReadReserveSession(metadata))), recipients[null].Count());
    }

    static IEnumerable<(TOwner? Owner, LootAddonEntry Entry)> GargulAwards<TOwner>(LuaValue? awards,
        Func<string?, string?, TOwner?> resolve, bool includeUnmatched) where TOwner : class
    {
        foreach (var (_, row) in Rows(awards))
        {
            var owner = resolve(Text(row, "awardedTo"), null);
            if (owner is null && !includeUnmatched) continue;
            if (ReadGargulAward(row) is { } entry) yield return (owner, entry);
        }
    }

    static LootAddonEntry? ReadGargulAward(LuaTable row)
    {
        if (ItemId(Field(row, "itemID")) is not { } itemId || UnixSeconds(row, "timestamp") is not { } timestamp) return null;
        var response = Field(row, "OS") is LuaBoolean { Value: true } ? "Off spec" : null;
        return LootAddonEntry.Create(Gargul, itemId, UnixDate(timestamp), timestamp, null, response, reserve: false);
    }

    static ReserveSession ReadReserveSession(LuaTable? metadata)
    {
        var timestamp = UnixSeconds(metadata, "raidStartsAt") ?? UnixSeconds(metadata, "importedAt") ?? UnixSeconds(metadata, "updatedAt");
        var key = MetadataId(metadata) is { } id ? $"id:{id}" : FormattableString.Invariant($"timestamp:{timestamp}");
        return new(key, timestamp is { } seconds ? UnixDate(seconds) : null);
    }

    static IEnumerable<MatchedEntry> GargulReserves(ILookup<CharacterId?, LuaTable> recipients, ReserveSession session)
    {
        foreach (var recipient in recipients)
        {
            if (recipient.Key is not { } owner) continue;
            foreach (var itemId in ReservedItems(recipient))
            {
                var sourceKey = FormattableString.Invariant($"{itemId}:{session.Key}");
                yield return new(owner, LootAddonEntry.FromSourceKey(Gargul, sourceKey, itemId, session.Date, null, null, reserve: true));
            }
        }
    }

    static IEnumerable<int> ReservedItems(IEnumerable<LuaTable> rows) =>
        rows.SelectMany(row => Entries(Field(row, "Items"))).Select(item => ItemId(item.Value)).OfType<int>().Distinct();

    static string? MetadataId(LuaTable? metadata) => Field(metadata, "id") switch
    {
        LuaString { Value: { Length: > 0 } id } => id,
        LuaNumber { Integer: { } id } => id.ToString(CultureInfo.InvariantCulture),
        _ => null
    };

    static int? ItemId(LuaValue? value) => value is LuaNumber { Integer: > 0 and <= int.MaxValue } item ? (int)item.Integer!.Value : null;
    static long? UnixSeconds(LuaTable? row, string field)
    {
        var seconds = (Field(row, field) as LuaNumber)?.Integer;
        return seconds is > 0 and <= 253402300799L ? seconds : null;
    }

    static string UnixDate(long timestamp) => DateTimeOffset.FromUnixTimeSeconds(timestamp).ToString(_dateFormat, CultureInfo.InvariantCulture);

    sealed record ReserveSession(string Key, string? Date);
}
