using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.History;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.Places.History.for_PlaceNoteHistory;

/// <summary>
/// The same events are folded by the legacy workspace journal and by the place note history. The list built from the
/// legacy journal alone and the list built with the place note source replacing its kinds must show the same rows.
/// </summary>
public class when_replaying_the_workspace_journal
{
    static readonly DateTimeOffset now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly PlaceNoteId first = new(Guid.NewGuid());
    static readonly PlaceNoteId second = new(Guid.NewGuid());
    static readonly PlaceNoteChangeSource source = new();

    static readonly object[] editsAndUndos =
    [
        new PlaceNoteSaved(first, Details("Elwynn Forest")),
        new PlaceNoteSaved(first, Details("Westfall")),
        new PlaceNoteSaved(second, Details("Duskwood")),
        new PlaceNoteRemoved(new(Guid.NewGuid())),
        new PlaceNoteSaved(second, Details("Duskwood")),
        new PlaceNoteRemoved(second),
        new ChangeUndone(3),
        new PlaceNoteRemoved(first),
        new PlaceNoteRestored(first, Details("Westfall"), now.AddMinutes(-1)),
        new ChangeUndone(8)
    ];

    // Sequence numbers are the 1-based positions. The first script: an edit supersedes the add before it, a removal of
    // an unknown note and a save that changes nothing leave no row, and two changes are undone (compensation, then marker).
    public static TheoryData<string, object[], int> Scripts => new()
    {
        {
            "edits, removals and undos",
            editsAndUndos,
            6
        },
        {
            "more changes than the journal keeps",
            [.. Enumerable.Range(0, RecentChanges.MaximumEntries + 10).Select(_ => (object)new PlaceNoteSaved(new(Guid.NewGuid()), Details("Tanaris")))],
            RecentChanges.MaximumEntries
        }
    };

    static PlaceNoteDetails Details(string zone) => new(new PlaceZone(zone), null, null, new PlaceNoteText("A note"), null);

    static (RecentChanges? Legacy, PlaceNoteHistory? History) Replay(object[] events)
    {
        RecentChanges? legacy = null;
        PlaceNoteHistory? history = null;
        ulong sequence = 0;
        foreach (var appended in events)
        {
            var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = now.AddMinutes(-1), SequenceNumber = ++sequence };
            (legacy, history) = appended switch
            {
                PlaceNoteSaved saved => (RecentChanges.Reduce(saved, legacy, context), PlaceNoteHistory.Reduce(saved, history, context)),
                PlaceNoteRemoved removed => (RecentChanges.Reduce(removed, legacy, context), PlaceNoteHistory.Reduce(removed, history, context)),
                PlaceNoteRestored restored => (RecentChanges.Reduce(restored, legacy, context), PlaceNoteHistory.Reduce(restored, history, context)),
                ChangeUndone undone => (RecentChanges.Reduce(undone, legacy, context), PlaceNoteHistory.Reduce(undone, history, context)),
                _ => throw new ArgumentOutOfRangeException(nameof(events), appended, "Unknown event.")
            };
        }

        return (legacy, history);
    }

    static ContributedChange[] Contributed(PlaceNoteHistory? history) =>
        [.. (history?.ToChanges() ?? []).Select(change => RecentChangeWindow.InLane(source, change))];

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Scripts))]
    public void should_list_the_rows_the_legacy_journal_lists(string script, object[] events, int rowCount)
    {
        var (legacy, history) = Replay(events);
        var contents = new WorkspaceContents(workspace, false, [], []);

        RecentChangeRow[] expected = [.. LegacyRecentChangeWindow.Rows(workspace, legacy, [], [], LegacyRecentChangeWindow.NoKinds, contents, now)];
        RecentChangeRow[] actual = [.. LegacyRecentChangeWindow.Rows(workspace, legacy, [], Contributed(history), source.ReplacesLegacyKinds, contents, now)];

        script.ShouldNotBeNull();
        expected.Length.ShouldEqual(rowCount);
        actual.Length.ShouldEqual(rowCount);
        for (var index = 0; index < expected.Length; index++)
        {
            actual[index].Change.ShouldNotBeNull();
            (actual[index] with { Change = null }).ShouldEqual(expected[index]);
        }
    }

    [Fact]
    public void should_refuse_a_superseded_change_with_the_reason_code_of_a_note()
    {
        var (legacy, history) = Replay(editsAndUndos);
        var contributed = Contributed(history);
        var superseded = LegacyRecentChangeWindow.WorkspaceJournal(workspace, legacy, contributed, source.ReplacesLegacyKinds).Single(entry => entry.Id == 1);

        var refusal = RecentChangeUndoPlans.Unavailable(
            RecentChangeWindow.AvailabilityOf(superseded.Contributed!, superseded.Superseded, now), superseded.Contributed!.Refusals);

        refusal.ShouldEqual(new RecentChangeRefusal(UndoProblem.Superseded.Message, UndoProblem.Superseded.Code));
    }
}
