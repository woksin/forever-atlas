using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Accounts.Import.LootAddons;

/// <summary>Reads the explicitly pinned subset only. The in-memory recipient field is used only to match the workspace roster.</summary>
static partial class LootAddonFile
{
    internal const string Gargul = "gargul";
    internal const string Council = "rclootcouncil";
    internal const int MaxBytes = 12 * 1024 * 1024;
    internal static readonly LuaParseLimits Limits = new(MaxInputBytes: MaxBytes);
    const string _dateFormat = "yyyy-MM-dd";

    internal static bool IsSupported(string? source) => source is Gargul or Council;

    internal static string Version(string source) => source == Gargul ? "8.1.4" : "Classic 1.6.0";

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

    internal static Matches Match(string source, IReadOnlyDictionary<string, LuaValue> values, LootAddonRoster roster) =>
        source == Gargul ? GargulEntries((LuaTable)values["GargulDB"], roster) :
            new(Awards(source, values, roster.QualifiedOwner).Select(hit => new MatchedEntry(hit.Owner!, hit.Entry)), 0);

    // Resolve recipients in the caller's roster, never return the labels or the upstream entry keys.
    internal static IEnumerable<(TOwner? Owner, LootAddonEntry Entry)> Awards<TOwner>(string source, IReadOnlyDictionary<string, LuaValue> values,
        Func<string?, string?, TOwner?> resolve, bool includeUnmatched = false) where TOwner : class => source == Gargul
        ? GargulAwards(Field((LuaTable)values["GargulDB"], "AwardHistory"), resolve, includeUnmatched)
        : Rows(Field((LuaTable)values["RCLootCouncilLootDB"], "factionrealm")).SelectMany(bucket =>
            CouncilAwards(bucket.Row, BucketRealm((bucket.Key as LuaString)?.Value), resolve, includeUnmatched));

    static LuaValue? Field(LuaTable? table, string field) => table is not null && table.TryGetField(field, out var value) ? value : null;
    static string? Text(LuaTable row, string field) => (Field(row, field) as LuaString)?.Value;

    static IEnumerable<KeyValuePair<LuaValue, LuaValue>> Entries(LuaValue? value) => value is LuaTable table
        ? table.Entries.Reverse().DistinctBy(entry => entry.Key)
        : [];

    static IEnumerable<(LuaValue Key, LuaTable Row)> Rows(LuaValue? value) =>
        Entries(value).Where(entry => entry.Value is LuaTable).Select(entry => (entry.Key, (LuaTable)entry.Value));

    internal sealed record MatchedEntry(CharacterId Owner, LootAddonEntry Entry);
    internal sealed record Matches(IEnumerable<MatchedEntry> Entries, int UnmatchedReserveRows);
}
