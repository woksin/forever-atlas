using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.History;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Talents.History.for_TalentPlanHistory;

public class when_an_undo_marker_follows
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly TalentBuild frost = new(new(Guid.NewGuid()), new("Frost"), []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    // Sequence 3 saves a build, 5 makes it the target, 6 restores no target.
    static TalentPlanHistory Stored()
    {
        var history = TalentPlanHistory.Reduce(new TalentBuildSaved(workspace, frost), null, At(3));
        history = TalentPlanHistory.Reduce(new TalentBuildTargetSet(workspace, frost.Id), history, At(5));
        return TalentPlanHistory.Reduce(new TalentPlanChangeRestored(workspace, null, null, null), history, At(6))!;
    }

    [Fact]
    public void should_mark_its_own_change_undone_and_the_entry_just_before_the_marker_as_the_undo()
    {
        var after = TalentPlanHistory.Reduce(new StreamChangeUndone(5), Stored(), At(7))!;

        after.Find(5)!.Undone.ShouldBeTrue();
        after.Find(6)!.UndoOf.ShouldEqual(5L);
        after.Find(3)!.Undone.ShouldBeFalse();
        after.Find(3)!.UndoOf.ShouldBeNull();
    }

    [Theory]
    [InlineData(5L, 9UL)] // Another slice's compensation sits between the talent plan entry and the marker.
    [InlineData(6L, 7UL)] // The adjacent entry is not newer than the change the marker names.
    public void should_not_tag_an_entry_as_the_undo_unless_it_is_adjacent_and_newer(long changeId, ulong marker)
    {
        var after = TalentPlanHistory.Reduce(new StreamChangeUndone(changeId), Stored(), At(marker))!;

        after.Find(changeId)!.Undone.ShouldBeTrue();
        after.Entries.Any(entry => entry.UndoOf is not null).ShouldBeFalse();
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_when_the_marker_names_another_slices_change()
    {
        var history = Stored();

        var after = TalentPlanHistory.Reduce(new StreamChangeUndone(4), history, At(12))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_drop_the_history_when_the_workspace_removes_the_character() =>
        TalentPlanHistory.Reduce(new WorkspaceItemRemoved(), Stored()).ShouldBeNull();
}
