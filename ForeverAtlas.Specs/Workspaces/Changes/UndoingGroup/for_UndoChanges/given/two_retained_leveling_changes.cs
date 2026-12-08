using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;

public class two_retained_leveling_changes : Specification
{
    protected const long FirstChange = 3;
    protected const long SecondChange = 4;
    protected readonly CommandScenario<UndoChanges> scenario = new();
    protected readonly WorkspaceId workspace = WorkspaceId.New();
    protected readonly CharacterId character = CharacterId.New();
    protected UndoChanges command = null!;
    protected StoredLevelingTarget firstTarget = null!;

    void Establish()
    {
        scenario.Clock(DateTimeOffset.UnixEpoch);
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new LevelingTargetChangeSource()));

        var batch = ImportBatchId.For(workspace, "initial");
        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [character.Value]));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(
            workspace, batch, "account", "alt", "Alt", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        // The three setup events above occupy sequence numbers 0 through 2.
        firstTarget = new(character, 14, "2031-06-01");
        scenario.Given.ForEventSource(workspace).Events(
            new LevelingTargetSet(workspace, firstTarget),
            new LevelingTargetSet(workspace, firstTarget with { Level = 15 }));
        command = new(workspace, [FirstChange, SecondChange], [workspace.Value]);
    }

    async Task Destroy() => await scenario.DisposeAsync();
}
