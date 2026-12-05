using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.BagSync;

/// <summary>
/// The importer's confirmation that one BagSync character is one existing Forever Atlas character.
/// Nothing is matched without it, and no realm, region or ruleset is taken from the BagSync key.
/// </summary>
public record BagSyncCharacterChoice(string BagSyncKey, CharacterId CharacterId);

static class BagSyncImport
{
    /// <summary>
    /// The batch is the file content together with the confirmed choices, so the same file with the same choices
    /// is recorded once, and confirming more characters later is a new batch.
    /// </summary>
    internal static BatchKey BatchKeyFor(string contentHash, IEnumerable<BagSyncCharacterChoice> choices)
    {
        var mapping = string.Join('\n', choices.Select(choice => FormattableString.Invariant($"{choice.CharacterId.Value:N}={choice.BagSyncKey}"))
            .Order(StringComparer.Ordinal));
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{contentHash}\n{mapping}")));
        return $"{BagSyncFile.Source}:{hash}";
    }
}
