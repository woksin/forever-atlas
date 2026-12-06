using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>An authored target keyed by the character identity in the backup file.</summary>
public record LevelingTargetExport(Guid CharacterId, int Level, string Date)
{
    internal LevelingTarget ToTarget(CharacterId owner) => new(owner, Level, Date);

    internal static bool Valid(LevelingTargetExport[] targets) => targets.Length <= LevelingTarget.MaximumTargets &&
        targets.All(row => row is not null && row.ToTarget(new(row.CharacterId)).IsValid()) &&
        targets.Select(row => row.CharacterId).Distinct().Count() == targets.Length;
}
