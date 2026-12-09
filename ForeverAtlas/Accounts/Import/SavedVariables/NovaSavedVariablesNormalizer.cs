using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>Reads only the instance and saved-instance fields verified in Nova Instance Tracker 2.38.</summary>
public static class NovaSavedVariablesNormalizer
{
    const string Version = "2.38";
    const string SourceId = "nova-instance-tracker";

    public static NormalizationResult Normalize(LuaValue root, Guid accountToken, string content)
    {
        if (accountToken == Guid.Empty)
            return new(null, [], ["Choose an opaque account token for this Nova Instance Tracker file. Reuse it for later imports of the same account."]);

        var warnings = new List<string>
        {
            "Nova Instance Tracker data is partial. Import an account's own SavedVariables, and use only one source's entry estimate per account."
        };
        try
        {
            if (root is not LuaTable database || Field(database, "global") is not LuaTable global || !IsPinnedVersion(global))
                return new(null, [], ["Expected Nova Instance Tracker 2.38 (NITdatabase.global with its 2.38 version marker)."]);

            var characters = ReadCharacters(global, warnings).ToArray();
            if (characters.Length is < 1 or > 200)
                return new(null, warnings, ["Nova Instance Tracker must contain 1 to 200 dated characters with instance data."]);

            var token = accountToken.ToString("N");
            var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
            return new(new(1, $"nova:{token}:{digest}", $"nova:{token}", token,
                new(SourceId, Version, 0), new("Unknown", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"),
                characters.Max(character => character.ObservedAt), characters), warnings, []);
        }
        catch (InvalidSavedVariablesException exception)
        {
            return new(null, warnings, [exception.Message]);
        }
    }

    internal static bool IsPinnedVersion(LuaTable global) => IsPinnedVersionMarker(Field(global, "versions"));

    internal static bool IsPinnedVersionMarker(LuaValue? marker) => marker is LuaTable
        { Entries: [{ Key: LuaNumber { Fractional: 2.38 }, Value: LuaNumber { Integer: > 0 } }] };

    internal static LayoutDifference? DescribeHardFailure(LuaTable global)
    {
        try
        {
            _ = ReadCharacters(global, []).ToArray();
            return null;
        }
        catch (InvalidSavedVariablesException exception)
        {
            return exception.Difference;
        }
    }

    static IEnumerable<ExportedCharacter> ReadCharacters(LuaTable global, List<string> warnings) => StringTables(global)
        .Where(pair => Field(pair.Table, "myChars") is LuaTable || Field(pair.Table, "instances") is LuaTable)
        .SelectMany(pair => ReadBucket(pair.Key, pair.Table, warnings))
        .Take(201);

    static IEnumerable<ExportedCharacter> ReadBucket(string key, LuaTable bucket, List<string> warnings)
    {
        var fields = new SavedVariablesFields(bucket, "NITdatabase.global[bucket]", warnings);
        var entries = (fields.Array("instances", ReadEntry, warnAboutUnknownFields: false) ?? []).Where(entry => entry.HasValue)
            .Select(entry => entry!.Value).ToLookup(entry => entry.Player, entry => entry.Entry, StringComparer.Ordinal);
        var characters = Field(bucket, "myChars") is LuaTable table
            ? StringTables(table).ToDictionary(pair => pair.Key, pair => pair.Table, StringComparer.Ordinal)
            : [];

        foreach (var name in characters.Keys.Union(entries.Select(group => group.Key), StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 128) continue;
            var log = entries[name].DistinctBy(entry => entry.RecordId).OrderByDescending(entry => entry.EntryInstant())
                .Take(ExportedInstanceEntries.MaximumEntries + 1).ToArray();
            if (log.Length > ExportedInstanceEntries.MaximumEntries)
                throw new InvalidSavedVariablesException("Nova Instance Tracker contains more than 200 instance entries for a character.");
            if (ReadCharacter(key, name, characters.GetValueOrDefault(name), log, warnings) is { } character)
                yield return character;
        }
    }

    static ExportedCharacter? ReadCharacter(string bucket, string name, LuaTable? character, ObservedInstanceEntry[] log, List<string> warnings)
    {
        var stampedAt = character is null ? null : new SavedVariablesFields(character, "NITdatabase.global[bucket].myChars[character]", warnings).OptionalTimestamp("time");
        var latest = log.FirstOrDefault()?.EntryInstant();
        var observedAt = Nullable.Compare(stampedAt, latest) > 0 ? stampedAt : latest;
        if (observedAt is null) return null;

        var lockouts = character is null ? null : ReadLockouts(character, warnings);
        if (lockouts is null && latest is null) return null;
        var instanceEntries = latest is null ? null : new ExportedInstanceEntries(ExportedInstanceEntries.CurrentVersion,
            SectionCompleteness.Partial, latest, log);
        var key = ForeverAtlasSavedVariablesNormalizer.SourceKeyFor($"nova:{bucket.Length.ToString(CultureInfo.InvariantCulture)}:{bucket}{name}");
        return new(key, name, null, null, null, null, observedAt.Value, new(Lockouts: lockouts, InstanceEntries: instanceEntries));
    }

    static (string Player, ObservedInstanceEntry Entry)? ReadEntry(SavedVariablesFields item)
    {
        // Do not expose or inspect the group, trade, cash, and chat fields, even when logging warnings.
        var type = item.OptionalText("type");
        if (type is not ("party" or "raid") || item.OptionalBoolean("isPvp") is true) return null;
        var player = Clean(item.OptionalText("playerName"), 128);
        var entered = item.OptionalTimestamp("enteredTime");
        if (player is null || entered is null) return null;

        var name = item.OptionalText("instanceName");
        name = name == "(Instance Name Not Found)" ? null : Clean(name, 96);
        var id = Positive(item.OptionalInt32("instanceID"));
        var difficultyId = Positive(item.OptionalInt32("difficultyID"));
        // Character scope supplies bucket/player identity. Array positions move; never use them as record ids.
        var fingerprint = FormattableString.Invariant($"{entered.Value.ToUnixTimeSeconds()}:{type}:{id}:{difficultyId}:{(id is null ? name : null)}");
        var recordKey = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)));
        var row = new ObservedInstanceEntry(recordKey, name, id, difficultyId, null, entered, null);
        return row.IsValid() ? (player, row) : null;
    }

    static ExportedLockouts? ReadLockouts(LuaTable character, List<string> warnings)
    {
        if (Field(character, "savedInstances") is not LuaTable table) return null;
        var rows = NumericTables(table).Take(101).ToArray();
        if (rows.Length > 100)
            throw new InvalidSavedVariablesException("Nova Instance Tracker contains more than 100 saved instances for a character.");

        var lockouts = rows.Select(row => new SavedVariablesFields(row, "NITdatabase.global[bucket].myChars[character].savedInstances[row]", warnings))
            .Select(ReadLockout).OfType<ObservedLockout>().ToArray();
        return new(SectionCompleteness.Partial, null, lockouts);
    }

    static ObservedLockout? ReadLockout(SavedVariablesFields row) =>
        Clean(row.OptionalText("name"), 96) is { } name && row.OptionalBoolean("locked") is { } locked
            ? new(name, null, Clean(row.OptionalText("difficultyName"), 64), locked, null, null, row.OptionalTimestamp("resetTime"))
            : null;

    static LuaValue Field(LuaTable table, string key) => table.TryGetField(key, out var value) ? value : LuaNil.Value;

    static IEnumerable<(string Key, LuaTable Table)> StringTables(LuaTable table) => table.Entries.Reverse()
        .DistinctBy(entry => entry.Key).Where(entry => entry.Key is LuaString && entry.Value is LuaTable)
        .Select(entry => (((LuaString)entry.Key).Value, (LuaTable)entry.Value));

    static IEnumerable<LuaTable> NumericTables(LuaTable table) => table.Entries.Reverse()
        .DistinctBy(entry => entry.Key).Where(entry => entry.Key is LuaNumber { Integer: >= 0 }).Select(entry => entry.Value).OfType<LuaTable>();

    static string? Clean(string? text, int max) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= max && !text.Any(character => char.IsControl(character) || character == '|') ? text : null;

    static int? Positive(int? value) => value > 0 ? value : null;
}
