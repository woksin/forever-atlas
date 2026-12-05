using System.Globalization;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.LootAddons;

/// <summary>Reads the explicitly pinned subset only. The in-memory recipient field is used only to match the workspace roster.</summary>
static class LootAddonFile
{
    internal const string Gargul = "gargul";
    internal const string Council = "rclootcouncil";
    internal const int MaxBytes = 12 * 1024 * 1024;
    internal static readonly LuaParseLimits Limits = new(MaxInputBytes: MaxBytes);
    const string _dateFormat = "yyyy-MM-dd";

    internal static bool IsSupported(string? source) => source is Gargul or Council;

    internal static string Version(string source) => source == Gargul ? "8.1.4 (unverified)" : "Classic 1.6.0 (unverified)";

    internal static Result<IReadOnlyDictionary<string, LuaValue>, ValidationResult> Parse(string source, string content)
    {
        if (!IsSupported(source)) return ValidationResult.Error("Choose a supported loot addon.", ["AdapterId"]);
        if (string.IsNullOrWhiteSpace(content)) return ValidationResult.Error("Choose a loot SavedVariables file.", ["Content"]);
        var parsed = LuaDataParser.Parse(content, Limits);
        if (parsed.Values is not { } values)
            return ValidationResult.Error("The file is not a supported loot SavedVariables file or exceeds the import limits.", ["Content"]);
        if (PinnedLayouts.Refusal(values, source) is { } drift) return drift;
        if (values.ContainsKey("GargulDB") && values.ContainsKey("RCLootCouncilLootDB"))
            return ValidationResult.Error("Choose a file with only one supported loot addon database.", ["Content"]);
        return Result<IReadOnlyDictionary<string, LuaValue>, ValidationResult>.Success(values);
    }

    internal static IEnumerable<MatchedEntry> Match(string source, IReadOnlyDictionary<string, LuaValue> values, IReadOnlyDictionary<string, CharacterId> roster) =>
        source == Gargul ? GargulEntries((LuaTable)values["GargulDB"], roster) : CouncilEntries((LuaTable)values["RCLootCouncilLootDB"], roster);

    static IEnumerable<MatchedEntry> GargulEntries(LuaTable root, IReadOnlyDictionary<string, CharacterId> roster) =>
        GargulAwards(Field(root, "AwardHistory"), roster).Concat(
            EntriesByRecipient(Field(Field(root, "SoftRes") as LuaTable, "Reserves"), roster, row => ReadGargul(row, reserve: true)));

    static IEnumerable<MatchedEntry> GargulAwards(LuaValue? awards, IReadOnlyDictionary<string, CharacterId> roster)
    {
        foreach (var (_, row) in Rows(awards))
        {
            if (FindOwner(Text(row, "awardedTo"), roster) is { } owner && ReadGargul(row, reserve: false) is { } entry)
                yield return new(owner, entry);
        }
    }

    static LootAddonEntry? ReadGargul(LuaTable row, bool reserve)
    {
        if (Field(row, "itemID") is not LuaNumber { Integer: > 0 and <= int.MaxValue } item) return null;
        var unix = (Field(row, "timestamp") as LuaNumber)?.Integer;
        if (unix is < 1 or > 253402300799L || (unix is null && !reserve)) return null;
        var date = unix is { } seconds ? DateTimeOffset.FromUnixTimeSeconds(seconds).ToString(_dateFormat, CultureInfo.InvariantCulture) : null;
        var instance = LootAddonEntry.KnownInstance(Text(row, "instance"));
        var response = reserve ? null : KnownResponse(row);
        return LootAddonEntry.Create(Gargul, (int)item.Integer!.Value, date, unix ?? 0, instance, response, reserve);
    }

    static IEnumerable<MatchedEntry> CouncilEntries(LuaTable root, IReadOnlyDictionary<string, CharacterId> roster) =>
        Rows(Field(root, "factionrealm")).SelectMany(bucket => EntriesByRecipient(bucket.Row, roster, ReadCouncil));

    static IEnumerable<MatchedEntry> EntriesByRecipient(LuaValue? list, IReadOnlyDictionary<string, CharacterId> roster, Func<LuaTable, LootAddonEntry?> read)
    {
        foreach (var (key, items) in Rows(list))
        {
            if (key is not LuaString recipient || FindOwner(recipient.Value, roster) is not { } owner) continue;
            foreach (var (_, row) in Rows(items))
            {
                if (read(row) is { } entry) yield return new(owner, entry);
            }
        }
    }

    static LootAddonEntry? ReadCouncil(LuaTable row)
    {
        if (ItemFromLink(Text(row, "lootWon")) is not { } itemId ||
            !DateOnly.TryParseExact(Text(row, "date"), "yyyy/MM/dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return null;
        var time = TimeOnly.TryParseExact(Text(row, "time"), "HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var clock)
            ? clock.Ticks : -1;
        return LootAddonEntry.Create(Council, itemId, date.ToString(_dateFormat, CultureInfo.InvariantCulture), time,
            LootAddonEntry.KnownInstance(Text(row, "instance")), KnownResponse(row), reserve: false);
    }

    static string? KnownResponse(LuaTable row) =>
        LootAddonEntry.KnownResponse(Text(row, "response")) ?? LootAddonEntry.KnownResponse(Text(row, "note"));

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

    static CharacterId? FindOwner(string? name, IReadOnlyDictionary<string, CharacterId> roster)
    {
        if (name is not { Length: > 0 and <= 160 }) return null;
        var separator = name.IndexOf('-');
        if (separator < 1 || separator == name.Length - 1) return null;
        var realm = string.Concat(name[(separator + 1)..].Where(character => !char.IsWhiteSpace(character)));
        return roster.GetValueOrDefault($"{name[..separator]}-{realm}");
    }

    static LuaValue? Field(LuaTable? table, string field) => table is not null && table.TryGetField(field, out var value) ? value : null;
    static string? Text(LuaTable row, string field) => (Field(row, field) as LuaString)?.Value;

    static IEnumerable<(LuaValue Key, LuaTable Row)> Rows(LuaValue? value) => value is LuaTable table
        ? table.Entries.Reverse().DistinctBy(entry => entry.Key).Where(entry => entry.Value is LuaTable).Select(entry => (entry.Key, (LuaTable)entry.Value))
        : [];

    internal sealed record MatchedEntry(CharacterId Owner, LootAddonEntry Entry);
}
