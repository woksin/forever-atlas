using System.Text.Json;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using Microsoft.AspNetCore.WebUtilities;
using static ForeverAtlas.Settings.Blizzard.BlizzardClient;

namespace ForeverAtlas.Settings.Blizzard.Profile;

internal static class ProfileSuggestions
{
    const int MaxRoster = 2000;
    const int MaxProviderCharacters = 2000;

    internal static ProfileCharacter[]? Read(JsonElement root, BlizzardConfiguration configuration)
    {
        if (Property(root, "wow_accounts") is not { ValueKind: JsonValueKind.Array } accounts) return null;
        var result = new List<ProfileCharacter>();
        var total = 0;
        foreach (var account in accounts.EnumerateArray())
        {
            if (Property(account, "characters") is not { ValueKind: JsonValueKind.Array } characters) continue;
            total += characters.GetArrayLength();
            if (total > MaxProviderCharacters) return null;
            foreach (var character in characters.EnumerateArray())
            {
                var name = Text(character, "name");
                if (name is not { Length: > 0 and <= 64 } || name.Any(char.IsControl) || !IsForever(character, configuration)) continue;
                // Keep unnamed/unknown facts out; still include a known character with an unknown level when finding duplicates.
                result.Add(new(name, Number(character, "level")));
            }
        }
        return [.. result];
    }

    internal static async Task<ProfileSuggestion[]> Match(IReadModels readModels, Guid workspace, string region,
        ProfileCharacter[] profile, DateTimeOffset checkedAt, CancellationToken token)
    {
        var id = new WorkspaceId(workspace);
        var roster = (await readModels.Current<CharacterDirectoryEntry>(
                character => character.WorkspaceId == id && !character.IsDemo && character.RetiredAt == null).WaitAsync(token))
            .Take(MaxRoster + 1).ToArray();
        if (roster.Length > MaxRoster) return [];

        var unique = profile.GroupBy(character => character.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1).ToDictionary(group => group.Key, group => group.Single().Level, StringComparer.OrdinalIgnoreCase);
        return [.. roster.GroupBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1).Select(group => group.Single())
            .Where(character => string.Equals(character.Region.Value, region, StringComparison.OrdinalIgnoreCase) &&
                unique.TryGetValue(character.Name.Value, out var level) && level is >= 1 and <= 100)
            .OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Select(character => new ProfileSuggestion(character.Id.Value, character.Name.Value, unique[character.Name.Value], "Blizzard API", checkedAt))];
    }

    static bool IsForever(JsonElement character, BlizzardConfiguration configuration)
    {
        // This provider link is only evidence of the namespace. Never follow a provider-supplied URL.
        var href = Text(Property(character, "character"), "href");
        return Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.IsDefaultPort &&
            uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 && uri.Host == configuration.ApiHost &&
            uri.AbsolutePath.StartsWith("/profile/wow/character/", StringComparison.Ordinal) &&
            QueryHelpers.ParseQuery(uri.Query).TryGetValue("namespace", out var space) && space.Count == 1 && space[0] == configuration.ProfileNamespace;
    }
}

internal sealed record ProfileSuggestion(Guid CharacterId, string Name, int Level, string Source, DateTimeOffset ObservedAt);
