using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;

namespace ForeverAtlas.Workspaces.Changes.Journal;

/// <summary>A change of a character's leveling target: the target before and after, either absent when there was none.</summary>
/// <param name="CharacterId">The character.</param>
/// <param name="Before">The target before the change.</param>
/// <param name="After">The target after the change.</param>
public record LevelingTargetChange(CharacterId CharacterId, StoredLevelingTarget? Before, StoredLevelingTarget? After);
