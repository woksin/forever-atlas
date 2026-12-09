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
/// A bulk edit of three changes: one the legacy workspace journal keeps, one a source contributes to the workspace
/// journal and one a source contributes on the character's stream, which the marker names.
/// </summary>
public class when_listing_a_marker_with_legacy_and_contributed_members : Specification
{
    const long Marker = 6;
    static readonly DateTimeOffset _at = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly Guid _group = Guid.NewGuid();
    RecentChangeRow[] _complete = null!;
    RecentChangeRow[] _withoutTheStreamMember = null!;

    void Because()
    {
        var tagged = At(3) with { Tags = [new Cratis.Chronicle.Tag(BulkEditRecorded.TagFor(_group))] };
        var journal = RecentChanges.Reduce(new WantedItemSet(_character, 1, null, null), null, tagged);
        var recorded = new BulkEditRecorded(_group, 3, [_character.Value]);
        journal = RecentChanges.Reduce(recorded, journal, At(Marker));
        var source = new BulkEditChangeSource();
        var markers = BulkEditHistory.Reduce(recorded, null, At(Marker)).ToChanges().Select(change => RecentChangeWindow.InLane(source, change));

        var onWorkspace = Member(new(_workspace.Value), 4, RecentChangeLane.Workspace);
        var onStream = Member(new(_character.Value), 5, RecentChangeLane.Stream);
        var contents = new WorkspaceContents(_workspace, false, [_character.Value], []);
        var now = _at.AddHours(1);
        _complete = [.. LegacyRecentChangeWindow.Rows(_workspace, journal, [], [.. markers, onWorkspace, onStream], source.ReplacesLegacyKinds, contents, now)];
        _withoutTheStreamMember = [.. LegacyRecentChangeWindow.Rows(_workspace, journal, [], [.. markers, onWorkspace], source.ReplacesLegacyKinds, contents, now)];
    }

    [Fact]
    public void should_list_only_the_marker() => _complete.Select(row => (row.Id, row.Kind)).ShouldEqual(new[] { (Marker, RecentChangeKind.BulkEdit) });

    [Fact]
    public void should_count_every_member() => _complete[0].GoalCount.ShouldEqual(3);

    [Fact]
    public void should_offer_the_undo_when_every_member_is_kept() => _complete[0].Undo.ShouldEqual(UndoAvailability.Available);

    [Fact]
    public void should_not_offer_the_undo_when_a_member_is_gone() => _withoutTheStreamMember[0].Undo.ShouldEqual(UndoAvailability.TargetGone);

    ContributedChange Member(ChangeStreamId stream, long id, RecentChangeLane lane) =>
        new(stream, id, _at, "specs.member", _character, null, null, false, null, _ => UndoAvailability.Available,
            BulkGroupId: _group, Workspace: _workspace, Lane: lane);

    EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_workspace) with { Occurred = _at, SequenceNumber = sequence };
}
