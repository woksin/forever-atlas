using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>Reads raid lockouts for locally scanned characters only, using AltStable's pinned flat format.</summary>
public static class AltStableSavedVariablesNormalizer
{
    public const string Revision = "f8a08226e1e5988daf1669a040191b4dcb4ac061";

    public static NormalizationResult Normalize(LuaValue root, Guid accountToken, string content)
    {
        if (accountToken == Guid.Empty)
            return new(null, [], ["Choose an opaque account token for this AltStable file. Reuse it for later imports of the same account."]);
        if (root is not LuaTable table)
            return new(null, [], ["AltStableDB must be a table."]);

        var warnings = new List<string> { "AltStable import includes only raid lockouts from locally scanned characters, not instance entries or synced data." };
        try
        {
            var characters = table.Entries.Reverse().DistinctBy(row => row.Key).Select(ReadCharacter)
                .OfType<ExportedCharacter>().Take(201).ToArray();
            if (characters.Length is < 1 or > 200)
                return new(null, warnings, ["AltStable must contain 1 to 200 locally scanned characters with dated raid lockouts."]);

            var alias = $"altstable:{accountToken:N}";
            var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
            return new(new(1, $"{alias}:{digest}", alias, alias, new("altstable", Revision, 0),
                new("Unknown", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"), characters.Max(character => character.ObservedAt), characters), warnings, []);
        }
        catch (InvalidSavedVariablesException exception)
        {
            return new(null, warnings, [exception.Message]);
        }
    }

    static ExportedCharacter? ReadCharacter(KeyValuePair<LuaValue, LuaValue> row)
    {
        if (row.Key is not LuaString { Value: var guid } || !guid.StartsWith("Player-", StringComparison.Ordinal) || guid.Length > 128 ||
            row.Value is not LuaTable character || !character.TryGetField("scannedHere", out var scanned) || scanned is not LuaBoolean { Value: true })
            return null;

        if (!character.TryGetField("name", out var name) || name is not LuaString { Value.Length: > 0 and <= 128 } player ||
            !character.TryGetField("lastUpdate", out var time) || time is not LuaNumber { Integer: > 0 and <= 253402300799 and var seenAt })
            return null;

        var saves = character.Entries.Reverse().DistinctBy(field => field.Key).Select(ReadLockout).OfType<ObservedLockout>().Take(101).ToArray();
        if (saves.Length == 0) return null;
        if (saves.Length > 100) throw new InvalidSavedVariablesException("AltStable contains more than 100 saved instances for a character.");

        // lastUpdate is the character timestamp, not a dedicated lockout capture timestamp.
        var lockouts = new ExportedLockouts(SectionCompleteness.Partial, null, saves);
        return new(ForeverAtlasSavedVariablesNormalizer.SourceKeyFor(guid), player.Value, null, null, null, null,
            DateTimeOffset.FromUnixTimeSeconds(seenAt), new(Lockouts: lockouts));
    }

    static ObservedLockout? ReadLockout(KeyValuePair<LuaValue, LuaValue> row)
    {
        if (row.Key is not LuaString { Value: var key } || !key.StartsWith("si_", StringComparison.Ordinal) ||
            key.StartsWith("si_boss_", StringComparison.Ordinal) || row.Value is not LuaString { Value: var value })
            return null;

        var boundary = key.LastIndexOf('@');
        if (boundary is <= 3 or > 99 || !int.TryParse(key.AsSpan(boundary + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var difficultyId))
            return null;

        var fields = value.Split('|', 5);
        if (fields.Length != 5 || !long.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var reset) || reset is <= 0 or > 253402300799)
            return null;

        var difficulty = fields[4] is { Length: > 0 and <= 64 } label ? label : null;
        return new(key[3..boundary], difficultyId > 0 ? difficultyId : null, difficulty, true, null, true,
            DateTimeOffset.FromUnixTimeSeconds(reset));
    }
}
