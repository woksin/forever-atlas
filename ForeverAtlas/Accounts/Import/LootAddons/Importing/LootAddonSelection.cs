using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.LootAddons.Importing;

internal static class LootAddonSelection
{
    const int _maxMatchedRows = 5000;

    internal static async Task<Result<LootAddonTarget[], ValidationResult>> Read(
        WorkspaceId workspaceId, WorkspaceContents? workspace, string adapterId, string content, IReadModels models, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(workspaceId)]);
        var parsed = LootAddonFile.Parse(adapterId, content);
        if (!parsed.TryGetResult(out var values)) return parsed.GetError();

        var members = workspace.CharacterIds.ToHashSet();
        var roster = (await models.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId).WaitAsync(cancellationToken))
            .Where(character => !character.IsDemo && character.LinkedInto is null && members.Contains(character.Id.Value))
            .Select(character => (Character: character, Name: QualifiedName(character)))
            .Where(candidate => candidate.Name is not null)
            .GroupBy(candidate => candidate.Name!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1 && group.Single().Character.RetiredAt is null)
            .ToDictionary(group => group.Key, group => group.Single().Character, StringComparer.OrdinalIgnoreCase);
        var matches = LootAddonFile.Match(adapterId, values, roster.ToDictionary(row => row.Key, row => row.Value.Id, StringComparer.OrdinalIgnoreCase))
            .DistinctBy(match => (match.Owner, match.Entry.RecordId)).Take(_maxMatchedRows + 1).ToArray();
        if (matches.Length > _maxMatchedRows)
            return ValidationResult.Error("The file contains too many matching loot records.", [nameof(content)]);

        var names = roster.Values.ToDictionary(character => character.Id, character => character.Name);
        return matches.GroupBy(match => match.Owner).OrderBy(group => names[group.Key].Value, StringComparer.OrdinalIgnoreCase)
            .Select(group => new LootAddonTarget(group.Key, names[group.Key], CharacterLootAddonHistory.Keep(group.Select(match => match.Entry)))).ToArray();
    }

    static string? QualifiedName(CharacterDetail character)
    {
        if (character.ClientBuild is not { Completeness: not SectionCompleteness.Unknown } build) return null;
        var realm = string.IsNullOrWhiteSpace(build.NormalizedRealm) ? build.Realm : build.NormalizedRealm;
        if (string.IsNullOrWhiteSpace(realm) || realm.Equals("Unknown", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(character.Name.Value)) return null;
        return $"{character.Name.Value}-{string.Concat(realm.Where(c => !char.IsWhiteSpace(c)))}";
    }
}

public sealed record LootAddonTarget(CharacterId CharacterId, CharacterName Name, LootAddonEntry[] Entries);
