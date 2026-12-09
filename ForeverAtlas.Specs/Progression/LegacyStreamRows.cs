using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression;

/// <summary>
/// Compares what a slice's history contributes to Recent changes with the rows the legacy stream journal holds for the
/// same events, so every migrated source is held to the same parity.
/// </summary>
static class LegacyStreamRows
{
    // Within the undo window of entries made at the Unix epoch.
    static readonly DateTimeOffset _now = DateTimeOffset.UnixEpoch.AddHours(1);

    internal static void ShouldRenderAs(
        this IEnumerable<ContributedChange> contributed, StreamChanges legacy, IRecentChangeSource source, WorkspaceId workspace, WorkspaceContents contents)
    {
        ContributedChange[] actual = [.. contributed];

        actual.Length.ShouldEqual(legacy.Entries.Length);
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index];
            var row = actual[index];
            row.StreamId.ShouldEqual(legacy.Id);
            row.Id.ShouldEqual(expected.Id);
            row.At.ShouldEqual(expected.At);
            row.LegacyKind.ShouldEqual(expected.Kind);
            row.OwnerId.ShouldEqual(expected.OwnerId);
            row.Label.ShouldEqual(expected.Label);
            (row.ItemId?.Value).ShouldEqual(expected.ItemId);
            row.Undone.ShouldEqual(expected.Undone);
            row.UndoOf.ShouldEqual(expected.UndoOf);
            row.CorrelationId.ShouldEqual(expected.CorrelationId);
            row.BulkGroupId.ShouldEqual(expected.BulkGroupId);
            row.AvailabilityAt(_now).ShouldEqual(legacy.AvailabilityOf(expected, _now));
        }

        // The list drops the legacy entries of the kinds the source replaces, so each change is listed once.
        LegacyRecentChangeWindow.Streams(workspace, contents, [legacy], actual, source.ReplacesLegacyKinds)
            .Select(entry => entry.Id).SequenceEqual(legacy.Entries.Select(entry => entry.Id)).ShouldBeTrue();
    }

    internal static int ListedIn(this IEnumerable<ContributedChange> contributed, IRecentChangeSource source, WorkspaceId workspace, WorkspaceContents? contents) =>
        LegacyRecentChangeWindow.Streams(workspace, contents, [], contributed, source.ReplacesLegacyKinds).Count;
}
