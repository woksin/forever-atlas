using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.Talents;

public record TalentBuildId(Guid Value) : ConceptAs<Guid>(Value);

public record TalentBuildName(string Value) : ConceptAs<string>(Value)
{
    public const int MaximumLength = 80;

    internal static bool IsValid(TalentBuildName? name) => name is { Value: not null } &&
        ExportedTalents.IsPlainText(name.Value.Trim(), MaximumLength);
}

/// <summary>A planned rank at an observed position. Names and positions are evidence, not catalog facts.</summary>
public record PlannedTalent(int TreeIndex, string? TreeName, int Index, string Name, int Tier, int Column, int Rank, int MaxRank)
{
    public const int MaximumEntries = ExportedTalents.MaximumTabs * ObservedTalentTab.MaximumTalents;

    internal bool IsValid() => TreeIndex is >= 1 and <= ExportedTalents.MaximumTabs &&
        (TreeName is null || ExportedTalents.IsPlainText(TreeName, 128)) && Rank > 0 &&
        new ObservedTalent(Index, Name, Tier, Column, Rank, MaxRank).IsValid();

    internal bool Matches(ObservedTalentTab tab, ObservedTalent talent) => TreeIndex == tab.Index && TreeName == tab.Name &&
        Index == talent.Index && Name == talent.Name && Tier == talent.Tier && Column == talent.Column && MaxRank == talent.MaxRank;

    internal static bool ValidAllocation(PlannedTalent[]? talents) => talents is { Length: <= MaximumEntries } &&
        talents.All(talent => talent is not null && talent.IsValid()) &&
        talents.DistinctBy(talent => (talent.TreeIndex, talent.Index)).Count() == talents.Length;
}

public record TalentBuild(TalentBuildId Id, TalentBuildName Name, PlannedTalent[] Talents)
{
    internal static bool Same(TalentBuild? left, TalentBuild? right) => left is null || right is null
        ? left is null && right is null
        : left.Id == right.Id && left.Name == right.Name && left.Talents.SequenceEqual(right.Talents);
}

internal static class TalentBuildCharacter
{
    internal const string NotAvailable = "Choose an active character in this workspace.";
    internal const string BuildNotFound = "That talent build is no longer saved for this character.";

    internal static bool IsActive(WorkspaceId workspaceId, CharacterId characterId, CharacterDetail? character, WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == workspaceId &&
        workspace?.Id == workspaceId && WorkspaceContents.OwnsCharacter(workspace, characterId);
}
