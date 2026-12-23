using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Recap.TimeCapsules;

internal sealed class CapsuleWorkspace
{
    internal static readonly DateOnly Today = new(2031, 5, 15);
    internal static readonly DateTimeOffset Now = new(2031, 5, 15, 12, 0, 0, TimeSpan.Zero);
    internal readonly WorkspaceId Id = WorkspaceId.New();
    internal readonly CharacterId CharacterId = CharacterId.New();
    internal WorkspaceContents Contents => new(Id, false, [CharacterId.Value], []);
    internal CharacterDirectoryEntry Character(int? level = null) =>
        new(CharacterId, Id, new("Willowmere"), null, null, level, null, GameRegion.Unknown, GameRuleset.Unknown, Now, false);

    internal CharacterPlayedTime Played(int level, DateTimeOffset at) =>
        new(CharacterId, Id, new("fixture"), at, [new("level-observed", ProgressSnapshotReason.LevelUp, at, Level: level)]);
}
