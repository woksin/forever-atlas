using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Characters.Journal.History;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Characters.Journal.History.for_JournalNoteHistory;

/// <summary>
/// The same events are folded by the legacy workspace journal and by the journal note history. The list built from the
/// legacy journal alone and the list built with the journal note source replacing its kinds must show the same rows.
/// </summary>
public class when_replaying_the_workspace_journal
{
    static readonly DateTimeOffset now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset occurred = now.AddMinutes(-1);
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId mage = new(Guid.NewGuid());
    static readonly CharacterId rogue = new(Guid.NewGuid());
    static readonly JournalNoteId first = new(Guid.NewGuid());
    static readonly JournalNoteId second = new(Guid.NewGuid());
    static readonly JournalNoteId fromBackup = new(Guid.NewGuid());
    static readonly JournalNoteChangeSource source = new();

    // Sequence numbers are the 1-based positions. An edit supersedes the add before it; an edit of an unknown note, an
    // unpin of an unpinned note and a restore from a backup leave no row; a deletion names the character of the note
    // that is gone; and two deletions are undone (compensation, then marker).
    static readonly object[] editsAndUndos =
    [
        new JournalNoteAdded(first, mage, Details("One")),
        new JournalNoteEdited(first, Details("Two")),
        new JournalNoteAdded(second, rogue, Details("Three")),
        new JournalNoteEdited(new(Guid.NewGuid()), Details("Nowhere")),
        new JournalNotePinChanged(second, false),
        new JournalNotePinChanged(second, true),
        new JournalNoteRestored(new(fromBackup, mage, Details("Kept"), occurred), FromBackup: true),
        new JournalNoteDeleted(second),
        new JournalNoteRestored(new(second, rogue, Details("Three"), occurred, null, occurred)),
        new ChangeUndone(8),
        new JournalNoteDeleted(fromBackup),
        new JournalNoteDeleted(first),
        new JournalNoteRestored(new(first, mage, Details("Two"), occurred, occurred)),
        new ChangeUndone(12)
    ];

    public static TheoryData<string, object[], int> Scripts => new()
    {
        {
            "edits, pins, deletions and undos",
            editsAndUndos,
            9
        },
        {
            "more changes than the journal keeps",
            [.. Enumerable.Range(0, RecentChanges.MaximumEntries + 10).Select(_ => (object)new JournalNoteAdded(new(Guid.NewGuid()), mage, Details("Many")))],
            RecentChanges.MaximumEntries
        }
    };

    static JournalNoteDetails Details(string text) => new(new JournalNoteText(text), [new JournalTag("raid")], null, null);

    static (RecentChanges? Legacy, JournalNoteHistory? History) Replay(object[] events)
    {
        RecentChanges? legacy = null;
        JournalNoteHistory? history = null;
        ulong sequence = 0;
        foreach (var appended in events)
        {
            var context = EventContext.EmptyWithEventSourceId(workspace) with { Occurred = occurred, SequenceNumber = ++sequence };
            switch (appended)
            {
                case JournalNoteAdded added:
                    legacy = RecentChanges.Reduce(added, legacy, context);
                    history = JournalNoteHistory.Reduce(added, history, context);
                    break;
                case JournalNoteEdited edited:
                    legacy = RecentChanges.Reduce(edited, legacy, context);
                    history = JournalNoteHistory.Reduce(edited, history, context);
                    break;
                case JournalNoteDeleted deleted:
                    legacy = RecentChanges.Reduce(deleted, legacy, context);
                    history = JournalNoteHistory.Reduce(deleted, history, context);
                    break;
                case JournalNotePinChanged changed:
                    legacy = RecentChanges.Reduce(changed, legacy, context);
                    history = JournalNoteHistory.Reduce(changed, history, context);
                    break;
                case JournalNoteRestored restored:
                    legacy = RecentChanges.Reduce(restored, legacy, context);
                    history = JournalNoteHistory.Reduce(restored, history, context);
                    break;
                case ChangeUndone undone:
                    legacy = RecentChanges.Reduce(undone, legacy, context);
                    history = JournalNoteHistory.Reduce(undone, history, context);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(events), appended, "Unknown event.");
            }
        }

        return (legacy, history);
    }

    static ContributedChange[] Contributed(JournalNoteHistory? history) =>
        [.. (history?.ToChanges() ?? []).Select(change => RecentChangeWindow.InLane(source, change))];

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Scripts))]
    public void should_list_the_rows_the_legacy_journal_lists(string script, object[] events, int rowCount)
    {
        var (legacy, history) = Replay(events);
        var contents = new WorkspaceContents(workspace, false, [mage.Value, rogue.Value], []);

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
