using System.Security.Cryptography;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.DataStore;

/// <summary>Explicit mapping from an active DataStore numeric ID to an existing workspace character.</summary>
public record DataStoreCharacterChoice(int DataStoreId, CharacterId CharacterId);

static class DataStoreImport
{
    internal static bool ValidChoices(DataStoreCharacterChoice[]? choices) =>
        choices is { Length: >= 1 and <= DataStoreFiles.MaxCharacters } &&
        choices.All(choice => choice is { DataStoreId: > 0, CharacterId: not null } && choice.CharacterId != CharacterId.NotSet) &&
        choices.Select(choice => choice.DataStoreId).Distinct().Count() == choices.Length &&
        choices.Select(choice => choice.CharacterId).Distinct().Count() == choices.Length;

    internal static BatchKey BatchKeyFor(string[] files, DataStoreCharacterChoice[] choices)
    {
        var fileHashes = files.Select(file => Convert.ToHexStringLower(SHA256.HashData(LuaDataParser.Utf8.GetBytes(file))))
            .Order(StringComparer.Ordinal);
        var mapping = choices.Select(choice => FormattableString.Invariant($"{choice.DataStoreId}={choice.CharacterId.Value:N}"))
            .Order(StringComparer.Ordinal);
        var key = string.Join('\n', fileHashes.Concat(mapping));
        return $"{DataStoreFiles.Source}:{Convert.ToHexStringLower(SHA256.HashData(LuaDataParser.Utf8.GetBytes(key)))}";
    }
}
