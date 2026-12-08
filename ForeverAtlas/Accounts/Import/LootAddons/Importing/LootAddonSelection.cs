using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.LootAddons.Importing;

internal static class LootAddonSelection
{
    const int _maxMatchedRows = 5000;

    internal static async Task<Result<LootAddonTargetSelection, ValidationResult>> Read(
        WorkspaceId workspaceId, WorkspaceContents? workspace, string adapterId, string content, IReadModels models, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            return ValidationResult.Error("Choose an existing non-demo workspace.", [nameof(workspaceId)]);
        var parsed = LootAddonFile.Parse(adapterId, content);
        if (!parsed.TryGetResult(out var values)) return parsed.GetError();

        var members = workspace.CharacterIds.ToHashSet();
        var characters = (await models.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId).WaitAsync(cancellationToken))
            .Where(character => !character.IsDemo && members.Contains(character.Id.Value)).ToArray();
        var roster = new LootAddonRoster(characters.Select(character => new LootAddonCharacter(
            character.Id, character.Name.Value, KnownRealm(character), character.RetiredAt is not null, character.LinkedInto is not null)));
        var matched = LootAddonFile.Match(adapterId, values, roster);
        var matches = matched.Entries.DistinctBy(match => (match.Owner, match.Entry.RecordId)).Take(_maxMatchedRows + 1).ToArray();
        if (matches.Length > _maxMatchedRows)
            return ValidationResult.Error("The file contains too many matching loot records.", [nameof(content)]);

        var names = characters.ToDictionary(character => character.Id, character => character.Name);
        var targets = matches.GroupBy(match => match.Owner).OrderBy(group => names[group.Key].Value, StringComparer.OrdinalIgnoreCase)
            .Select(group => new LootAddonTarget(group.Key, names[group.Key], CharacterLootAddonHistory.Keep(group.Select(match => match.Entry)))).ToArray();
        return new LootAddonTargetSelection(targets, matched.UnmatchedReserveRows);
    }

    static string? KnownRealm(CharacterDetail character)
    {
        if (character.ClientBuild is not { Completeness: not SectionCompleteness.Unknown } build) return null;
        return string.IsNullOrWhiteSpace(build.NormalizedRealm) ? build.Realm : build.NormalizedRealm;
    }
}

internal sealed record LootAddonTargetSelection(LootAddonTarget[] Targets, int UnmatchedReserveRows);

public sealed record LootAddonTarget(CharacterId CharacterId, CharacterName Name, LootAddonEntry[] Entries);
