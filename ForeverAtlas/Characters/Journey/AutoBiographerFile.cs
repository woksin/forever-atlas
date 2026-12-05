using System.Security.Cryptography;
using System.Text;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Characters.Journey;

/// <summary>
/// A per-character AutoBiographer SavedVariables file read into journey moments. The file does not name its
/// character, so the person importing it chooses which character it belongs to.
/// </summary>
/// <param name="SourceId">Opaque hash of the addon's stored character GUID, when the file has one.</param>
/// <param name="Moments">The supported moments, in file order.</param>
/// <param name="Skipped">Events left out, by reason.</param>
/// <param name="Warnings">Notes about the file.</param>
public sealed record AutoBiographerFile(
    string? SourceId,
    IReadOnlyList<JourneyMoment> Moments,
    IReadOnlyList<JourneySkippedKind> Skipped,
    IReadOnlyList<string> Warnings)
{
    public const int MaxEvents = 50_000;
    const int MaxTextLength = 128;
    const long EarliestTimestamp = 1_100_000_000;
    const long LatestTimestamp = 4_102_444_800;
    const int HighestLevel = 100;

    // Verified against AutoBiographerEnum.EventSubType (Enum.lua). Only the kinds in Read are imported.
    static readonly Dictionary<long, string> _knownSubTypes = new()
    {
        [0] = "BossKill", [1] = "FirstAcquiredItem", [2] = "FirstKill", [3] = "GuildJoined", [4] = "GuildLeft",
        [5] = "GuildRankChanged", [6] = "LevelUp", [7] = "PlayerDeath", [8] = "QuestTurnIn", [9] = "SkillMilestone",
        [10] = "SpellLearned", [11] = "SubZoneFirstVisit", [12] = "ZoneFirstVisit", [13] = "ReputationLevelChanged",
        [14] = "BattlegroundJoined", [15] = "BattlegroundLost", [16] = "BattlegroundWon", [17] = "ArenaJoined",
        [18] = "ArenaLost", [19] = "ArenaWon", [20] = "Custom", [21] = "StatisticMilestone", [22] = "FirstEquippedItem"
    };

    public static Result<AutoBiographerFile, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return ValidationResult.Error(
                $"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).",
                ["Content"]);
        }

        var assignments = parsed.Values!;
        if (assignments.GetValueOrDefault("AUTOBIOGRAPHER_EVENTS_CHAR") is not LuaTable events)
        {
            return ValidationResult.Error(
                "Choose the character's AutoBiographer.lua from its own SavedVariables folder (WTF/Account/<account>/<realm>/<character>/SavedVariables).",
                ["Content"]);
        }

        if (PinnedLayouts.Refusal(assignments, "autobiographer") is { } drift) return drift;

        if (events.Entries.Count > MaxEvents)
        {
            return ValidationResult.Error($"The file has more than {MaxEvents} events, which is more than can be imported.", ["Content"]);
        }

        return Read(assignments, events);
    }

    static AutoBiographerFile Read(IReadOnlyDictionary<string, LuaValue> assignments, LuaTable events)
    {
        var warnings = new List<string>();
        var skipped = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var creatures = new Lazy<Dictionary<LuaValue, string>>(() => CreatureNames(assignments.GetValueOrDefault("AUTOBIOGRAPHER_CATALOGS_CHAR")));
        var moments = new List<JourneyMoment>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var entry in events.Entries)
        {
            if (entry.Value is not LuaTable row)
            {
                Skip(skipped, "Malformed event");
                continue;
            }

            var fields = new SavedVariablesFields(row, "AUTOBIOGRAPHER_EVENTS_CHAR[]", warnings);
            try
            {
                var subType = fields.OptionalInteger("SubType");
                if (subType is null || !_knownSubTypes.TryGetValue(subType.Value, out var label))
                {
                    Skip(skipped, "Unrecognized event type");
                    continue;
                }

                var moment = ReadMoment(subType.Value, row, fields, creatures);
                if (moment is null)
                {
                    Skip(skipped, label);
                    continue;
                }

                var basis = $"{(int)moment.Kind}|{moment.OccurredAt.ToUnixTimeSeconds()}|{moment.Number}|{moment.Subject}|{moment.Detail}";
                var ordinal = seen.GetValueOrDefault(basis);
                seen[basis] = ordinal + 1;
                moments.Add(moment with { Key = KeyFor(basis, ordinal) });
            }
            catch (InvalidSavedVariablesException)
            {
                Skip(skipped, "Malformed event");
            }
        }

        return new(SourceIdOf(assignments.GetValueOrDefault("AUTOBIOGRAPHER_INFO_CHAR")), moments,
            [.. skipped.Select(pair => new JourneySkippedKind(pair.Key, pair.Value))], warnings);
    }

    // Returns null for an event of a kind the app does not import. Throws for a supported kind with an unusable shape.
    static JourneyMoment? ReadMoment(long subType, LuaTable row, SavedVariablesFields fields, Lazy<Dictionary<LuaValue, string>> creatures)
    {
        if (subType is not (0 or 6 or 7 or 8 or 11 or 12))
        {
            return null;
        }

        var seconds = fields.Integer("Timestamp");
        if (seconds is < EarliestTimestamp or > LatestTimestamp)
        {
            throw fields.Invalid("Timestamp", "is outside the supported range");
        }

        var at = DateTimeOffset.FromUnixTimeSeconds(seconds);
        return subType switch
        {
            6 => new(string.Empty, JourneyMomentKind.LevelReached, at, null, Level(fields), null),
            7 => Death(at, row, fields, creatures),
            8 => new(string.Empty, JourneyMomentKind.QuestTurnedIn, at, Text(fields, "QuestTitle"), fields.PositiveInt32("QuestId"), null),
            11 => new(string.Empty, JourneyMomentKind.SubZoneFirstVisited, at, Text(fields, "SubZoneName"), null, null),
            12 => new(string.Empty, JourneyMomentKind.ZoneFirstVisited, at, Text(fields, "ZoneName"), null, null),
            _ => new(string.Empty, JourneyMomentKind.BossKilled, at, Text(fields, "BossName"), fields.PositiveInt32("BossId"), null)
        };
    }

    // Killer names are kept only for creatures the catalog says are creatures. Players and pets are never named.
    static JourneyMoment Death(DateTimeOffset at, LuaTable row, SavedVariablesFields fields, Lazy<Dictionary<LuaValue, string>> creatures)
    {
        var level = fields.OptionalInt32("KillerLevel");
        var environment = fields.OptionalText("EnvironmentalType");
        var detail = environment is "Drowning" or "Falling" ? environment : null;
        string? killer = null;
        if (row.TryGetField("KillerCuid", out var cuid) && cuid is not LuaNil)
        {
            creatures.Value.TryGetValue(cuid, out killer);
        }

        return new(string.Empty, JourneyMomentKind.Died, at, killer, level is > 0 ? level : null, detail);
    }

    static int Level(SavedVariablesFields fields) => fields.Int32("LevelNum") is > 0 and <= HighestLevel and var level
        ? level
        : throw fields.Invalid("LevelNum", "is outside the supported level range");

    static string Text(SavedVariablesFields fields, string field) => fields.Text(field) is { Length: <= MaxTextLength } value
        ? value
        : throw fields.Invalid(field, $"must be at most {MaxTextLength} characters");

    static Dictionary<LuaValue, string> CreatureNames(LuaValue? catalogs)
    {
        var names = new Dictionary<LuaValue, string>();
        if (catalogs is not LuaTable root || !root.TryGetField("UnitCatalog", out var catalog) || catalog is not LuaTable units)
        {
            return names;
        }

        foreach (var unit in units.Entries)
        {
            if (unit.Value is LuaTable row &&
                row.TryGetField("UType", out var type) && type is LuaNumber { Integer: 0 } &&
                row.TryGetField("Name", out var name) && name is LuaString { Value: { Length: > 0 and <= MaxTextLength } value })
            {
                names[unit.Key] = value;
            }
        }

        return names;
    }

    static string? SourceIdOf(LuaValue? info) =>
        info is LuaTable table && table.TryGetField("PlayerGuid", out var guid) && guid is LuaString { Value: { Length: > 0 and <= 128 } value }
            ? Hash($"autobiographer-source|{value}")
            : null;

    static string KeyFor(string basis, int ordinal) => Hash($"autobiographer-moment|{basis}|{ordinal}");

    static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0, 16).ToLowerInvariant();

    static void Skip(SortedDictionary<string, int> skipped, string label) => skipped[label] = skipped.GetValueOrDefault(label) + 1;
}
