using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.BulkEditing.History;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_BulkEditHistory;

/// <summary>
/// Three bulk edits on the workspace stream: one whose single member is kept, one that was undone, and one whose two
/// members were never kept. The legacy journal lists their markers; so does the list once the marker source replaces them.
/// </summary>
public class when_replaying_what_the_legacy_journal_folded : Specification
{
    static readonly DateTimeOffset _at = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly Guid _kept = Guid.NewGuid();
    readonly Guid _undone = Guid.NewGuid();
    RecentChangeRow[] _legacy = null!;
    RecentChangeRow[] _served = null!;

    void Because()
    {
        (object Event, ulong Sequence, Guid? Group)[] events =
        [
            (new WantedItemSet(_character, 1, null, null), 3, _kept),
            (new BulkEditRecorded(_kept, 1, []), 4, null),
            (new WantedItemSet(_character, 2, null, null), 5, _undone),
            (new BulkEditRecorded(_undone, 1, []), 6, null),
            (new BulkEditUndone(6), 7, null),
            (new BulkEditRecorded(Guid.NewGuid(), 2, []), 8, null),
        ];

        RecentChanges? journal = null;
        BulkEditHistory? history = null;
        foreach (var (appended, sequence, group) in events)
        {
            var context = At(sequence, group);
            switch (appended)
            {
                case WantedItemSet set:
                    journal = RecentChanges.Reduce(set, journal, context);
                    break;
                case BulkEditRecorded recorded:
                    journal = RecentChanges.Reduce(recorded, journal, context);
                    history = BulkEditHistory.Reduce(recorded, history, context);
                    break;
                case BulkEditUndone undone:
                    journal = RecentChanges.Reduce(undone, journal, context);
                    history = BulkEditHistory.Reduce(undone, history);
                    break;
            }
        }

        var source = new BulkEditChangeSource();
        var contents = new WorkspaceContents(_workspace, false, [_character.Value], []);
        var now = _at.AddHours(1);
        _legacy = [.. LegacyRecentChangeWindow.Rows(_workspace, journal, [], [], LegacyRecentChangeWindow.NoKinds, contents, now)];
        _served = [.. LegacyRecentChangeWindow.Rows(
            _workspace, journal, [], history!.ToChanges().Select(change => RecentChangeWindow.InLane(source, change)),
            source.ReplacesLegacyKinds, contents, now)];
    }

    [Fact]
    public void should_list_each_marker_once_newest_first() => _served.Select(row => row.Id).ShouldEqual(new long[] { 8, 6, 4 });

    [Fact]
    public void should_say_whether_each_bulk_edit_can_be_undone() => _served.Select(row => row.Undo).ShouldEqual(
        new[] { UndoAvailability.TargetGone, UndoAvailability.Undone, UndoAvailability.Available });

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields() => _served.Select(Shown).ShouldEqual(_legacy.Select(Shown).ToArray());

    static (long, DateTimeOffset, RecentChangeKind, int, UndoAvailability, long?, Guid?, Guid?, string?, CharacterId?) Shown(RecentChangeRow row) =>
        (row.Id, row.At, row.Kind, row.GoalCount, row.Undo, row.UndoOf, row.CorrelationId, row.StreamId, row.Label, row.OwnerId);

    EventContext At(ulong sequence, Guid? group)
    {
        var context = EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = _at, SequenceNumber = sequence };
        return group is { } id ? context with { Tags = [new Cratis.Chronicle.Tag(BulkEditRecorded.TagFor(id))] } : context;
    }
}
