using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Chronicle.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Queue;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget.given;

public class an_active_character : Specification
{
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected readonly CharacterId character = new(Guid.NewGuid());
    protected readonly CommandScenario<SetLevelingTarget> scenario = new();
    protected SetLevelingTarget command = null!;

    void Establish()
    {
        var now = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        scenario.Clock(now);
        scenario.Given.ForEventSource(workspace).ReadModel(new WorkspaceContents(workspace, [character.Value], [], [], [], [], [], false));
        scenario.Given.ForEventSource(character).ReadModel(new CharacterDirectoryEntry(character, workspace, "Alt", null, null, 12, null, "eu", "forever", now, false));
        command = new(workspace, character, new(14), new(new DateOnly(2031, 6, 1)));
    }

    protected void Queue(CharacterId[] entries) => scenario.Given.ForEventSource(workspace).ReadModel(new LevelingQueueOrder(workspace, entries));
    void Destroy() => scenario.Dispose();
}
