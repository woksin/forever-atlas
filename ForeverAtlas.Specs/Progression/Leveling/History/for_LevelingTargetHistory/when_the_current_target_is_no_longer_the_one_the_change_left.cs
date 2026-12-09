using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Progression.Leveling.History.for_LevelingTargetHistory;

public class when_the_current_target_is_no_longer_the_one_the_change_left
{
    [Fact]
    public void should_report_the_target_gone_rather_than_offer_the_undo()
    {
        var workspace = WorkspaceId.New();
        var character = new CharacterId(Guid.NewGuid());
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };
        StoredLevelingTarget Target(int level) => new(character, level, "2031-06-01");

        // The later change is marked undone without a compensation, so it no longer supersedes the first, yet the book still holds its target.
        var history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(14)), null, At(3));
        history = LevelingTargetHistory.Reduce(new LevelingTargetSet(workspace, Target(15)), history, At(4));
        history = LevelingTargetHistory.Reduce(new StreamChangeUndone(4), history, At(5))!;

        var first = history.ToChanges().Single(change => change.Id == 3);

        first.AvailabilityAt(DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.TargetGone);
    }
}
