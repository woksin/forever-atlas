using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.LootAddons;

static partial class LootAddonFile
{
    static readonly CultureInfo _councilDateCulture = new CultureInfo("")
    {
        DateTimeFormat = new DateTimeFormatInfo { Calendar = new GregorianCalendar { TwoDigitYearMax = 2099 } }
    };
    static readonly string[] _councilDates = ["yyyy/MM/dd", "d/M/yy"];

    static IEnumerable<MatchedEntry> CouncilEntries(LuaTable root, LootAddonRoster roster) =>
        Rows(Field(root, "factionrealm")).SelectMany(bucket => CouncilAwards(bucket.Row, BucketRealm((bucket.Key as LuaString)?.Value), roster));

    static IEnumerable<MatchedEntry> CouncilAwards(LuaTable bucket, string? realm, LootAddonRoster roster)
    {
        foreach (var (key, awards) in Rows(bucket))
        {
            if (roster.QualifiedOwner((key as LuaString)?.Value, realm) is not { } owner) continue;
            foreach (var entry in Rows(awards).Select(award => ReadCouncilAward(award.Row)).OfType<LootAddonEntry>())
                yield return new(owner, entry);
        }
    }

    static string? BucketRealm(string? bucket)
    {
        const string separator = " - ";
        var boundary = bucket?.IndexOf(separator, StringComparison.Ordinal) ?? -1;
        return boundary > 0 ? bucket![(boundary + separator.Length)..].Trim() : null;
    }

    static LootAddonEntry? ReadCouncilAward(LuaTable row)
    {
        if (Text(row, "id") is not { Length: > 0 } id) return null;
        if (ItemFromLink(Text(row, "lootWon")) is not { } itemId ||
            !DateOnly.TryParseExact(Text(row, "date"), _councilDates, _councilDateCulture, DateTimeStyles.None, out var date)) return null;
        var instance = Text(row, "instance");
        var delimiter = instance?.LastIndexOf('-') ?? -1;
        return LootAddonEntry.FromSourceKey(Council, id, itemId, date.ToString(_dateFormat, CultureInfo.InvariantCulture),
            LootAddonEntry.KnownInstance(delimiter >= 0 ? instance![..delimiter] : instance),
            LootAddonEntry.KnownResponse(Text(row, "response")), reserve: false);
    }

    static int? ItemFromLink(string? link)
    {
        const string marker = "|Hitem:";
        var start = link?.IndexOf(marker, StringComparison.Ordinal) ?? -1;
        if (link is null || start < 0) return null;
        var payload = link.AsSpan(start + marker.Length);
        var close = payload.IndexOf("|h", StringComparison.Ordinal);
        if (close < 0) return null;
        payload = payload[..close];
        var end = payload.IndexOf(':');
        if (end >= 0) payload = payload[..end];
        return int.TryParse(payload, NumberStyles.None, CultureInfo.InvariantCulture, out var itemId) && itemId > 0 ? itemId : null;
    }
}
