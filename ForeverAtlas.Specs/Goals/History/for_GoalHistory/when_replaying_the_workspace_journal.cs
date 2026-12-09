using Cratis.Chronicle.Events;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Specs.Goals.History.given;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Goals.History.for_GoalHistory;

/// <summary>
/// The Recent changes list is built twice from the same stream: from the frozen workspace journal alone, and with the
/// goals' source replacing its kinds. Apart from the key the source adds, the rows must be the same.
/// </summary>
public class when_replaying_the_workspace_journal : a_replayed_goal_journal
{
    // How many events of the script are replayed, and how many changes of another slice follow them.
    public static TheoryData<string, int, int> Streams => new()
    {
        { "every goal kind, an undo and a bulk edit, all inside the cap", Script.Length, 0 },
        { "an undo whose marker is the newest event", 16, 0 },
        { "a bulk edit whose marker is the newest event", 18, 0 },
        { "later changes of another slice push the oldest goal changes out of the shared cap", Script.Length, 40 },
        { "later changes of another slice push every goal change out", Script.Length, RecentChanges.MaximumEntries }
    };

    static RecentChangeRow[] Rows(RecentChanges legacy, GoalHistory? own)
    {
        var contents = new WorkspaceContents(Workspace, false, [Character.Value], []);
        if (own is null) return [.. LegacyRecentChangeWindow.Rows(Workspace, legacy, [], [], LegacyRecentChangeWindow.NoKinds, contents, Now)];

        var source = new GoalChangeSource();
        return [.. LegacyRecentChangeWindow.Rows(
            Workspace, legacy, [], own.ToChanges().Select(change => RecentChangeWindow.InLane(source, change)), source.ReplacesLegacyKinds, contents, Now)];
    }

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Streams))]
    public void should_list_the_rows_the_workspace_journal_listed(string reason, int events, int wantedItemsAfter)
    {
        var (legacy, own) = Replay(events, wantedItemsAfter);

        var before = Rows(legacy, null);
        var after = Rows(legacy, own);

        reason.ShouldNotBeNull();
        after.Select(row => row with { Change = null }).SequenceEqual(before).ShouldBeTrue();
        after.Select(row => row.Id).Distinct().Count().ShouldEqual(after.Length);
    }

    [Fact]
    public void should_key_every_goal_row_and_no_other()
    {
        var (legacy, own) = Replay(Script.Length);
        var replaced = new GoalChangeSource().ReplacesLegacyKinds;

        Rows(legacy, own).All(row => (row.Change is not null) == replaced.Contains(row.Kind)).ShouldBeTrue();
    }

    [Fact]
    public void should_tag_the_compensation_beside_the_marker_as_the_undo()
    {
        var (_, own) = Replay(Script.Length);

        (own!.Find(14)!.Undone, own.Find(15)!.UndoOf).ShouldEqual((true, (long?)14));
    }

    [Fact]
    public void should_leave_the_entries_alone_when_the_marker_names_another_slices_change()
    {
        var (_, own) = Replay(15);

        own!.Undo(13, 40).Entries.SequenceEqual(own.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_show_a_later_member_of_a_group_what_the_earlier_undo_leaves()
    {
        var (_, own) = Replay(4);
        var at = EventContext.EmptyWithEventSourceId(Workspace) with { Occurred = Now, SequenceNumber = 100UL };

        var after = own!.After(new AccountGoalRenamed(A, "A"), at).Undo(4, 101);

        (after.AvailabilityOf(after.Find(4)!, Now), after.AvailabilityOf(after.Find(100)!, Now), after.Goals.Single(goal => goal.Id == A).Name)
            .ShouldEqual((UndoAvailability.Undone, UndoAvailability.NotSupported, "A"));
    }
}
