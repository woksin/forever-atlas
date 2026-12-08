using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Today.Export.Recommendations;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Addon.Export;

internal static class AddonExportScope
{
    internal static async Task<(CharacterAddonIdentity? Identity, GameBuild? Build, string? Refusal)> Resolve(
        IReadModels models, WorkspaceId workspaceId, CharacterId characterId, string characterKey)
    {
        var identity = (await models.Current<CharacterAddonIdentity>(candidate => candidate.WorkspaceId == workspaceId))
            .FirstOrDefault(candidate => candidate.Id == characterId);
        if (identity is null)
        {
            return (null, null, "The character has no addon identity in this workspace: it was never imported from the addon.");
        }

        var batch = (await models.Current<ImportedGameBuild>(candidate => candidate.WorkspaceId == workspaceId))
            .FirstOrDefault(candidate => candidate.Id == identity.LatestBatchId);
        if (batch?.Source.Value != "forever-atlas-addon" || !Fits(characterKey, 120) || KeyDigest(characterKey) != identity.CharacterKey.Value)
        {
            return (null, null, "The supplied local character key does not match a SavedVariables import.");
        }
        if (batch.GameBuild is not { } build || build == GameBuild.Unknown || string.IsNullOrWhiteSpace(build.Value))
        {
            return (null, null, "The game build of the character's last import is unknown, and the addon only accepts a dataset for its exact build.");
        }

        return (identity, build, null);
    }

    // Plain text for the addon: no control or invisible formatting characters and no WoW markup delimiter.
    internal static string Clean(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text.Normalize(NormalizationForm.FormC))
        {
            var category = char.GetUnicodeCategory(character);
            if (character == '|' || category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned)
            {
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString().Trim();
    }

    internal static bool Fits(string text, int maximum) => text.Length > 0 && text.Length <= maximum;

    internal static void Require(List<string> rejections, string field, string value, int maximum)
    {
        if (!Fits(value, maximum) || value != Clean(value))
        {
            rejections.Add($"{field} is empty, longer than {maximum} characters or holds characters the addon rejects.");
        }
    }

    static string KeyDigest(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..32];
}
