using System.Security.Cryptography;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.AllTheThings;

/// <summary>Translates the verified ATT caches only. Neither legacy caches nor catalog data are collection evidence.</summary>
static class AllTheThingsFile
{
    internal const int MaxAliasLength = 80;
    internal const int MaxBytes = 16 * 1024 * 1024;
    internal const string Revision = "ee629c531431370afd0dc8b3d0b69dc4d0690f0c";
    internal static readonly SourceName Source = new("AllTheThings");

    const int MaxCharacters = 200;
    const int MaxIds = 75_000;
    const string AccountVariable = "ATTAccountWideData";
    const string CharacterVariable = "ATTCharacterData";
    internal static readonly LuaParseLimits Limits = new(MaxInputBytes: MaxBytes, MaxDepth: 32, MaxEntries: 500_000, MaxEntriesPerTable: 100_000);
    static readonly string[] Categories = ["BattlePets", "Factions", "FlightPaths", "Mounts", "Quests", "Spells", "Toys"];

    internal static Result<AttCollections, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, Limits);
        if (parsed.Error is { } error)
        {
            return ValidationResult.Error($"Could not read literal SavedVariables data at line {error.Line}, column {error.Column} ({error.Reason}).",
                ["Content"], state: error.Reason.ToString());
        }

        if (PinnedLayouts.Refusal(parsed.Values!, "allthethings") is { } drift) return drift;

        try
        {
            var remainingIds = MaxIds;
            var account = ReadCategories(OptionalTable(parsed.Values!.GetValueOrDefault(AccountVariable), AccountVariable),
                AccountVariable, accountWide: true, ref remainingIds);
            var characters = ReadCharacters(OptionalTable(parsed.Values!.GetValueOrDefault(CharacterVariable), CharacterVariable), ref remainingIds);
            return account.Length == 0 && characters.Length == 0
                ? ValidationResult.Error("No supported AllTheThings collection tables were found. Choose the account-level AllTheThings.lua file.", ["Content"])
                : new AttCollections(account, characters);
        }
        catch (InvalidSavedVariablesException invalid)
        {
            return ValidationResult.Error(invalid.Message, ["Content"]);
        }
    }

    internal static bool ValidAlias(string? alias) =>
        alias is not null && IsDisplayText(alias, MaxAliasLength);

    static bool IsDisplayText(string text, int maxLength) =>
        text.Length <= maxLength && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);

    internal static bool CanHash(string? content)
    {
        if (content is not { Length: > 0 and <= MaxBytes }) return false;
        try
        {
            return LuaDataParser.Utf8.GetByteCount(content) <= MaxBytes;
        }
        catch (System.Text.EncoderFallbackException)
        {
            return false;
        }
    }

    internal static ImportBatchId BatchId(WorkspaceId workspaceId, string alias, string content) => new(
        ObservationIdentifier.For("att-file", workspaceId, alias.Trim(), Convert.ToHexString(SHA256.HashData(LuaDataParser.Utf8.GetBytes(content)))));

    static AttCharacterCollection[] ReadCharacters(LuaTable? table, ref int remainingIds)
    {
        if (table is null) return [];
        if (table.Entries.Count > MaxCharacters)
        {
            throw new InvalidSavedVariablesException($"{CharacterVariable} must have at most {MaxCharacters} character entries.");
        }

        var characters = new List<AttCharacterCollection>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (key, value) in table.Entries)
        {
            if (key is not LuaString { Value: var guid } || !IsDisplayText(guid, 128) ||
                value is not LuaTable character || !keys.Add(guid))
            {
                throw new InvalidSavedVariablesException($"{CharacterVariable} must have unique character keys with table values.");
            }

            var categories = ReadCategories(character, "ATTCharacterData character", accountWide: false, ref remainingIds);
            if (categories.Length > 0)
            {
                characters.Add(new(guid, Text(character, "name"), Text(character, "realm"), categories));
            }
        }
        return [.. characters.OrderBy(character => character.CharacterKey, StringComparer.Ordinal)];
    }

    static AttCollectionCategory[] ReadCategories(LuaTable? scope, string path, bool accountWide, ref int remainingIds)
    {
        if (scope is null) return [];
        var timestamps = !accountWide && scope.TryGetField("TimeStamps", out var savedTimes) ? savedTimes as LuaTable : null;
        var categories = new List<AttCollectionCategory>();
        foreach (var name in Categories)
        {
            if (scope.TryGetField(name, out var value) && OptionalTable(value, $"{path}.{name}") is { } map)
            {
                remainingIds -= map.Entries.Count;
                if (remainingIds < 0)
                {
                    throw new InvalidSavedVariablesException($"Supported collection tables exceed {MaxIds} entries in total.");
                }

                categories.Add(new(name, ReadIds(map, $"{path}.{name}", accountWide), CacheUpdatedAt(timestamps, name)));
            }
        }
        return [.. categories];
    }

    static int[] ReadIds(LuaTable map, string path, bool accountWide)
    {
        var seen = new HashSet<int>();
        var collected = new List<int>();
        foreach (var (key, value) in map.Entries)
        {
            if (key is not LuaNumber { Integer: > 0 and <= int.MaxValue and var id } ||
                !seen.Add((int)id))
            {
                throw new InvalidSavedVariablesException($"{path} must use unique positive integer IDs as keys.");
            }

            if (IsCollected(value, path, accountWide)) collected.Add((int)id);
        }
        collected.Sort();
        return [.. collected];
    }

    static bool IsCollected(LuaValue value, string path, bool accountWide) => value switch
    {
        LuaBoolean marker => marker.Value,
        LuaNil => false,
        LuaNumber { Integer: 1 } => true,
        LuaNumber { Integer: 2 } => accountWide,
        _ => throw new InvalidSavedVariablesException($"{path} contains an unsupported collection marker.")
    };

    static LuaTable? OptionalTable(LuaValue? value, string path) => value switch
    {
        null or LuaNil => null,
        LuaTable table => table,
        _ => throw new InvalidSavedVariablesException($"{path} must be a table when present.")
    };

    static string? Text(LuaTable table, string field) =>
        table.TryGetField(field, out var raw) && raw is LuaString { Value: var text } && IsDisplayText(text, 128) ? text : null;

    static DateTimeOffset? CacheUpdatedAt(LuaTable? table, string name) =>
        table is not null && table.TryGetField(name, out var raw) && raw is LuaNumber { Integer: > 0 and <= 253402300799 and var seconds }
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
}

public sealed record AttCollections(AttCollectionCategory[] Account, AttCharacterCollection[] Characters);

public sealed record AttCollectionCategory(string Category, int[] CollectedIds, DateTimeOffset? CacheUpdatedAt);

public sealed record AttCharacterCollection(string CharacterKey, string? Name, string? Realm, AttCollectionCategory[] Categories);
