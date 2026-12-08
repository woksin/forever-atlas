using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Chronicle.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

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
        var batch = ImportBatchId.For(workspace, "initial");
        // The directory, not the workspace import index, establishes this queued character's ownership.
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(ImportBatchId.For(workspace, "later"), [CharacterId.New().Value]));
        scenario.Given.ForEventSource(character).Events(new CharacterArchived(workspace),
            new CharacterObserved(workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", now, false));
        command = new(workspace, character, new(14), new("2031-06-01"));
    }

    protected void Queue(CharacterId[] entries) => scenario.Given.ForEventSource(workspace).Events(new LevelingQueueOrderSet(entries));
    void Destroy() => scenario.Dispose();
}
