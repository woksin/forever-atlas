using Cratis.Chronicle.Events;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Recap.WeeklyReview.Reflection.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Recap.WeeklyReview.Reflection.History.for_WeeklyReflectionHistory;

public class when_replaying_legacy_history_with_an_undo
{
    const string Week = "2030-01-07";
    const string OtherWeek = "2030-01-14";
    static readonly DateTimeOffset _at = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = _at, SequenceNumber = sequence };

        // Saved, the same save again (no change), edited, another week saved, the edit undone by writing the first
        // reflection back, then the other week cleared.
        (object Event, ulong Sequence)[] events =
        [
            (new WeeklyReflectionSaved(new(Week, "Farming", "", "")), 3),
            (new WeeklyReflectionSaved(new(Week, "Farming", "", "")), 4),
            (new WeeklyReflectionSaved(new(Week, "Farming", "Raids", "")), 5),
            (new WeeklyReflectionSaved(new(OtherWeek, "", "", "Gold")), 6),
            (new WeeklyReflectionSaved(new(Week, "Farming", "", "")), 7),
            (new ChangeUndone(5), 8),
            (new WeeklyReflectionSaved(WeeklyReflection.Blank(OtherWeek)), 9),
        ];

        RecentChanges? legacy = null;
        WeeklyReflectionHistory? history = null;
        foreach (var (appended, sequence) in events)
        {
            if (appended is WeeklyReflectionSaved saved)
            {
                legacy = RecentChanges.Reduce(saved, legacy, At(sequence));
                history = WeeklyReflectionHistory.Reduce(saved, history, At(sequence));
            }
            else
            {
                legacy = RecentChanges.Reduce((ChangeUndone)appended, legacy, At(sequence));
                history = WeeklyReflectionHistory.Reduce((ChangeUndone)appended, history, At(sequence));
            }
        }

        var now = _at.AddHours(1);
        history!.Reflections!.Weeks.ShouldEqual(legacy!.Reflections!.Weeks);
        history.Entries.Select(entry => (entry.Id, entry.WeekStart, entry.Before, entry.After, entry.Undone, entry.UndoOf, history.AvailabilityOf(entry, now)))
            .ShouldEqual(legacy.Entries.Select(entry =>
                (entry.Id, entry.Reflection!.WeekStart, entry.Reflection.Before, entry.Reflection.After, entry.Undone, entry.UndoOf, legacy.AvailabilityOf(entry, now))).ToArray());
        history.ToChanges().Select(change => (change.LegacyKind, change.Label, change.OwnerId, Touches: string.Join(',', change.Touches!)))
            .ShouldEqual(legacy.Entries.Select(entry =>
                ((RecentChangeKind?)entry.Kind, entry.NoteLabel ?? entry.GoalName, entry.OwnerId, Touches: string.Join(',', entry.Touches))).ToArray());
    }
}
