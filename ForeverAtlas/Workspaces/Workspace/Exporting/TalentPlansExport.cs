using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.Plans;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>Authored allocations and the one target, by the original workspace's character identity.</summary>
public record TalentPlansExport(Guid CharacterId, TalentBuild[] Builds, TalentBuildId? TargetBuildId)
{
    internal static bool Valid(TalentPlansExport[] entries) => entries.Length <= Import.WorkspaceImportLimits.MaxCharacters &&
        entries.All(entry => entry is not null && entry.IsValid()) && entries.DistinctBy(entry => entry.CharacterId).Count() == entries.Length;

    bool IsValid() => CharacterId != Guid.Empty && Builds is { Length: > 0 and <= CharacterTalentPlans.MaximumBuilds } &&
        Builds.All(build => build is { Id.Value: var id } && id != Guid.Empty && TalentBuildName.IsValid(build.Name) &&
            PlannedTalent.ValidAllocation(build.Talents)) && Builds.DistinctBy(build => build.Id).Count() == Builds.Length &&
        (TargetBuildId is null || Builds.Any(build => build.Id == TargetBuildId));

    internal TalentBuild[] CanonicalBuilds() => [.. Builds.OrderBy(build => build.Id.Value).Select(build => build with
    {
        Name = new(build.Name.Value.Trim()),
        Talents = [.. build.Talents.OrderBy(talent => talent.TreeIndex).ThenBy(talent => talent.Index)]
    })];
}
