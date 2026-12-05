using Cratis.Arc.Validation;
using Cratis.Monads;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>
/// Positive quest completion evidence from the pinned Questie and RestedXP layouts in ADR 0101.
/// Neither layout provides an observation time or an authoritative complete log.
/// </summary>
public sealed record QuestProgressFile(string Source, string SourceRevision, QuestProgressCharacter[] Characters)
{
    public const string QuestieSource = "Questie";
    public const string QuestieRevision = "84fb343c35a1d00c5af5d983a39e6f27f246b180";
    public const string RestedXpSource = "RestedXP";
    public const string RestedXpRevision = "20d585c85ed642c378eb776f8ef1dccfea691efa";
    public const int MaxCharacterKeyLength = 128;
    const int MaxCharacters = 200;
    const int MaxQuestIds = 20000;

    public static Result<QuestProgressFile, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Error is { } error)
        {
            return Invalid($"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).");
        }

        if (PinnedLayouts.Refusal(parsed.Values!, "questie", "restedxp") is { } drift) return drift;

        var questie = parsed.Values!.GetValueOrDefault("QuestieConfig") as LuaTable;
        var restedXp = parsed.Values!.GetValueOrDefault("RXPCTrackingData") as LuaTable;
        if ((questie is null) == (restedXp is null))
        {
            return Invalid("Choose one Questie account SavedVariables file or one RestedXP per-character SavedVariables file.");
        }

        var characters = (questie is not null ? QuestieCharacters(questie) : RestedXpCharacters(restedXp!))
            .Take(MaxCharacters + 1).ToArray();
        if (characters.Length == 0)
        {
            return Invalid("No supported character quest completions were found. Questie needs a saved completion map; RestedXP needs an unambiguous leveling tracker profile with quest turn-ins.");
        }
        if (characters.Length > MaxCharacters || characters.Any(character => character.CompletedQuestIds.Length > MaxQuestIds))
        {
            return Invalid("The quest file exceeds the supported character or quest limits.");
        }

        return questie is not null
            ? new QuestProgressFile(QuestieSource, QuestieRevision, characters)
            : new QuestProgressFile(RestedXpSource, RestedXpRevision, characters);
    }

    static IEnumerable<QuestProgressCharacter> QuestieCharacters(LuaTable root)
    {
        foreach (var entry in DistinctEntries(Table(root, "char")))
        {
            if (entry is { Key: LuaString { Value: { Length: > 0 and <= MaxCharacterKeyLength } key }, Value: LuaTable character })
            {
                var ids = DistinctEntries(Table(character, "complete"))
                    .Where(field => field.Value is LuaBoolean { Value: true })
                    .Select(field => QuestId(field.Key));
                if (Character(key, ids) is { } found) yield return found;
            }
        }
    }

    static IEnumerable<QuestProgressCharacter> RestedXpCharacters(LuaTable root)
    {
        // This is a per-character file. If AceDB lists several bindings, do not guess who gained the XP.
        var bindings = DistinctEntries(Table(root, "profileKeys")).Take(2).ToArray();
        if (bindings.Length != 1 || bindings[0] is not
            { Key: LuaString { Value: { Length: > 0 and <= MaxCharacterKeyLength } key }, Value: LuaString profileName })
        {
            yield break;
        }

        if (Table(Table(root, "profiles"), profileName.Value) is { } profile &&
            HasUnambiguousLevelHistory(profile) && Character(key, LevelQuestIds(profile)) is { } found)
        {
            yield return found;
        }
    }

    static bool HasUnambiguousLevelHistory(LuaTable profile)
    {
        if (!profile.TryGetField("trackedGuid", out var guid) || guid is not LuaString { Value.Length: > 0 }) return false;
        return !profile.TryGetField("levelsArchive", out var archive) || archive is LuaNil or LuaTable { Entries.Count: 0 };
    }

    static IEnumerable<int> LevelQuestIds(LuaTable profile) => DistinctEntries(Table(profile, "levels"))
        .Where(level => QuestId(level.Key) > 0)
        .SelectMany(level => DistinctEntries(Table(level.Value as LuaTable, "quests")))
        .Where(zone => zone.Key is LuaString && zone.Value is LuaTable)
        .SelectMany(zone => DistinctEntries(zone.Value as LuaTable))
        .Where(quest => quest.Value is LuaNumber { Integer: > 0 })
        .Select(quest => QuestId(quest.Key));

    static IEnumerable<KeyValuePair<LuaValue, LuaValue>> DistinctEntries(LuaTable? table) =>
        (table?.Entries ?? []).Reverse().DistinctBy(entry => entry.Key);

    static LuaTable? Table(LuaTable? table, string field) =>
        table is not null && table.TryGetField(field, out var value) ? value as LuaTable : null;

    static int QuestId(LuaValue key) => key is LuaNumber { Integer: > 0 and <= int.MaxValue and var value } ? (int)value : 0;

    static QuestProgressCharacter? Character(string key, IEnumerable<int> ids)
    {
        var completed = ids.Where(id => id > 0).Distinct().Take(MaxQuestIds + 1).Order().ToArray();
        return completed.Length == 0 ? null : new(key, completed);
    }

    static ValidationResult Invalid(string message) => ValidationResult.Error(message, ["Content"]);
}

public sealed record QuestProgressCharacter(string Key, int[] CompletedQuestIds);
