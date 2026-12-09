using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetHistory;

public class when_the_workspace_is_deleted
{
    [Fact]
    public void should_forget_the_history()
    {
        var workspace = WorkspaceId.New();
        var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = 3UL };
        var history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, new(new CharacterId(Guid.NewGuid()), 14, "2031-06-01")), null, context);

        LevelingTargetHistory.Reduce(new WorkspaceDeleted(), history).ShouldBeNull();
    }
}
