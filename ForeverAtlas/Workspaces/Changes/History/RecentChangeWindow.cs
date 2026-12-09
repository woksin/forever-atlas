using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>One retained entry of a stream, contributed by a slice's own history.</summary>
internal sealed class WindowEntry(ContributedChange contributed)
{
    internal ContributedChange Contributed { get; } = contributed;

    internal ChangeStreamId StreamId => Contributed.StreamId;

    internal long Id => Contributed.Id;

    internal DateTimeOffset At => Contributed.At;

    internal Guid? BulkGroupId => Contributed.BulkGroupId;

    /// <summary>Gets a value indicating whether a later change of the stream touches what this change wrote.</summary>
    internal bool Superseded { get; init; }
}

/// <summary>One retained entry of the workspace journal, contributed by a slice's own history in the workspace lane.</summary>
internal sealed class WorkspaceWindowEntry(ContributedChange contributed)
{
    internal ContributedChange Contributed { get; } = contributed;

    internal long Id => Contributed.Id;

    internal DateTimeOffset At => Contributed.At;

    internal Guid? BulkGroupId => Contributed.BulkGroupId;

    /// <summary>Gets the bulk edit this entry is the marker of, when it is one.</summary>
    internal BulkMarker? Marker => Contributed.Bulk is { } group ? new BulkMarker(Contributed.Id, Contributed.At, Contributed.Undone, group) : null;

    /// <summary>Gets a value indicating whether a later change of the workspace journal touches what this change wrote.</summary>
    internal bool Superseded { get; init; }
}

/// <summary>The marker of a bulk edit as the workspace journal keeps it.</summary>
/// <param name="Id">The sequence number of the marker.</param>
/// <param name="At">When the bulk edit was made.</param>
/// <param name="Undone">Whether the bulk edit was undone.</param>
/// <param name="Group">The members the marker stands for.</param>
internal sealed record BulkMarker(long Id, DateTimeOffset At, bool Undone, BulkEditGroup Group);

/// <summary>
/// The rules that decide which changes Recent changes lists, in one place for the list and for undo: only the
/// workspace's own streams, the newest <see cref="RecentChangeLimits.MaximumStreamEntries"/> entries of each stream, the
/// newest <see cref="RecentChangeLimits.MaximumWorkspaceEntries"/> of the workspace journal, bulk members hidden, the 7-day
/// window and at most <see cref="RecentChangeRow.MaximumRows"/> rows, newest first. Every change is contributed by a
/// slice's own history (ADR 0227); nothing else is read.
/// </summary>
internal static class RecentChangeWindow
{
    /// <summary>A source's change in the source's lane. The source says its lane once; its changes need not repeat it.</summary>
    /// <param name="source">The source.</param>
    /// <param name="change">One of its changes.</param>
    /// <returns>The change, in the lane of its source.</returns>
    internal static ContributedChange InLane(IRecentChangeSource source, ContributedChange change) =>
        change.Lane == source.Lane ? change : change with { Lane = source.Lane };

    /// <summary>
    /// The entries kept in the workspace journal: the newest <see cref="RecentChangeLimits.MaximumWorkspaceEntries"/> of
    /// those contributed in the workspace lane on the workspace stream, in the order they were contributed.
    /// </summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contributed">The contributed changes.</param>
    /// <returns>The entries kept.</returns>
    internal static IReadOnlyList<WorkspaceWindowEntry> WorkspaceJournal(WorkspaceId workspaceId, IEnumerable<ContributedChange> contributed)
    {
        ContributedChange[] own = [.. contributed.Where(change => IsOnWorkspace(change, workspaceId))];
        WorkspaceWindowEntry[] all = [.. own.Select(change => new WorkspaceWindowEntry(change) { Superseded = IsSuperseded(change, own) })];
        var kept = all.OrderByDescending(entry => entry.Id).Take(RecentChangeLimits.MaximumWorkspaceEntries).ToHashSet(ReferenceEqualityComparer.Instance);
        return [.. all.Where(entry => kept.Contains(entry))];
    }

    /// <summary>
    /// Whether a contributed change can be undone at an instant. What the source says stands, except that a change it
    /// finds available, or finds its target changed, is superseded when a later change of its journal touches what it wrote.
    /// </summary>
    /// <param name="change">The contributed change.</param>
    /// <param name="superseded">Whether such a later change exists, as the window found.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal static UndoAvailability AvailabilityOf(ContributedChange change, bool superseded, DateTimeOffset now)
    {
        var own = change.AvailabilityAt(now);
        return superseded && own is UndoAvailability.Available or UndoAvailability.TargetGone ? UndoAvailability.Superseded : own;
    }

    // A later change of the same journal that is neither undone nor the result of an undo and touches a part this change wrote.
    static bool IsSuperseded(ContributedChange change, IEnumerable<ContributedChange> journal) =>
        change.Touches is { Count: > 0 } touches &&
        journal.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null, Touches: not null } && later.Touches.Intersect(touches).Any());

    /// <summary>
    /// Whether a contributed change is one of the workspace journal's: it is in the workspace lane, on the workspace's
    /// own stream, and names no other workspace. It is listed without asking what the workspace holds.
    /// </summary>
    /// <param name="change">The contributed change.</param>
    /// <param name="workspaceId">The workspace.</param>
    /// <returns>True when the change joins the workspace journal's entries.</returns>
    internal static bool IsOnWorkspace(ContributedChange change, WorkspaceId workspaceId) =>
        change.Lane == RecentChangeLane.Workspace && change.StreamId.Value == workspaceId.Value &&
        (change.Workspace is null || change.Workspace == workspaceId);

    /// <summary>
    /// Whether a stream belongs to the workspace: its events named the workspace, or it is the workspace's market
    /// preferences or one of its characters. A stream is never used for a workspace that is deleted or unknown:
    /// a stream that got no removal when its workspace was deleted can still have one (ADR 0202).
    /// </summary>
    /// <param name="streamId">The stream.</param>
    /// <param name="named">The workspace its events named, when they did.</param>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <returns>True when the stream's changes are listed for the workspace.</returns>
    internal static bool BelongsTo(Guid streamId, WorkspaceId? named, WorkspaceId workspaceId, WorkspaceContents? contents) =>
        contents is { IsDeleted: false } && contents.Id == workspaceId && (named is { } workspace
            ? workspace == workspaceId
            : streamId == SellPreferencesId.For(workspaceId).Value || streamId == DealPreferencesId.For(workspaceId).Value ||
                contents.CharacterIds.Contains(streamId));

    /// <summary>
    /// The entries kept on the workspace's streams: the newest <see cref="RecentChangeLimits.MaximumStreamEntries"/> of each
    /// stream's contributed changes of the stream lane, in the order they were contributed; nothing is sorted.
    /// </summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="contributed">The contributed changes.</param>
    /// <returns>The entries kept.</returns>
    internal static IReadOnlyList<WindowEntry> Streams(WorkspaceId workspaceId, WorkspaceContents? contents, IEnumerable<ContributedChange> contributed)
    {
        ContributedChange[] own =
        [
            .. contributed.Where(change =>
                change.Lane == RecentChangeLane.Stream && BelongsTo(change.StreamId.Value, change.Workspace, workspaceId, contents))
        ];
        WindowEntry[] all =
        [
            .. own.Select(change => new WindowEntry(change)
            {
                Superseded = IsSuperseded(change, own.Where(other => other.StreamId == change.StreamId))
            })
        ];
        var kept = all.GroupBy(entry => entry.StreamId.Value)
            .SelectMany(stream => stream.OrderByDescending(entry => entry.Id).Take(RecentChangeLimits.MaximumStreamEntries))
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return [.. all.Where(entry => kept.Contains(entry))];
    }

    /// <summary>The rows of the list.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contributed">The contributed changes.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The changes inside the undo window, newest first.</returns>
    internal static IEnumerable<RecentChangeRow> Rows(
        WorkspaceId workspaceId, IEnumerable<ContributedChange> contributed, WorkspaceContents? contents, DateTimeOffset now)
    {
        if (contents is { IsDeleted: true }) return [];

        ContributedChange[] changes = [.. contributed];
        var window = Streams(workspaceId, contents, changes);
        var journal = WorkspaceJournal(workspaceId, changes);
        var onWorkspace = journal
            .Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChangeLimits.UndoWindow)
            .Select(entry => RowOf(workspaceId, entry, journal, window, now));
        var onStreams = window
            .Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChangeLimits.UndoWindow)
            .Select(entry => RowOf(workspaceId, entry.Contributed, entry.Superseded, now, onStream: true));
        return [.. onWorkspace.Concat(onStreams).OrderByDescending(row => row.Id).Take(RecentChangeRow.MaximumRows)];
    }

    // The marker of a bulk edit is available by what the list keeps; its source cannot see the members.
    static RecentChangeRow RowOf(
        WorkspaceId workspaceId, WorkspaceWindowEntry entry, IReadOnlyList<WorkspaceWindowEntry> journal, IReadOnlyList<WindowEntry> window, DateTimeOffset now)
    {
        var change = entry.Contributed;
        var row = RowOf(workspaceId, change, entry.Superseded, now, onStream: false);
        return change.Bulk is { } group ? row with { Undo = BulkAvailability(change.Undone, group, journal, window) } : row;
    }

    // A source that names no kind has none on the wire; its rows are described by their key. A change of the workspace
    // lane has no stream in its row: undo finds it in the workspace journal.
    static RecentChangeRow RowOf(WorkspaceId workspaceId, ContributedChange change, bool superseded, DateTimeOffset now, bool onStream)
    {
        var details = change.Details;
        return new RecentChangeRow(
            change.Id, workspaceId, change.At, change.LegacyKind ?? default, details?.GoalId, details?.GoalName, details?.PriorGoalName,
            change.Bulk?.ChangeCount ?? details?.GoalCount ?? 1, change.OwnerId, change.ItemId?.Value, AvailabilityOf(change, superseded, now), change.UndoOf, change.CorrelationId,
            onStream ? change.StreamId.Value : (Guid?)null, change.Label, details?.OtherCharacterId, details?.PinnedSection, change.Change.Value);
    }

    // The members of a bulk edit are counted where the list keeps them: the workspace journal's entries and the entries
    // of the streams the edit named.
    static UndoAvailability BulkAvailability(bool undone, BulkEditGroup group, IReadOnlyList<WorkspaceWindowEntry> journal, IReadOnlyList<WindowEntry> window)
    {
        if (undone) return UndoAvailability.Undone;
        var workspaceCount = journal.Count(member => member.BulkGroupId == group.GroupId);
        var streamCount = window.Count(member => member.BulkGroupId == group.GroupId && group.StreamIds.Contains(member.StreamId.Value));
        return workspaceCount + streamCount == group.ChangeCount ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }
}
