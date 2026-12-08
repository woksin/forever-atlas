// Frozen legacy oracle (D5, D25): the window Recent changes and undo used while the legacy journals were still read,
// moved here unchanged (names prefixed) so the slices' histories can be held to what the legacy journals listed.
// No new members.
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>One retained entry of a stream: from the legacy stream journal (with that journal), or contributed by a source.</summary>
internal sealed class LegacyWindowEntry(StreamChanges? journal, StreamChange? legacy, ContributedChange? contributed)
{
    internal StreamChanges? Journal { get; } = journal;

    internal StreamChange? Legacy { get; } = legacy;

    internal ContributedChange? Contributed { get; } = contributed;

    internal ChangeStreamId StreamId => Journal?.Id ?? Contributed!.StreamId;

    internal long Id => Legacy?.Id ?? Contributed!.Id;

    internal DateTimeOffset At => Legacy?.At ?? Contributed!.At;

    internal Guid? BulkGroupId => Legacy is not null ? Legacy.BulkGroupId : Contributed!.BulkGroupId;

    /// <summary>Gets a value indicating whether a later change of the stream touches what this contributed change wrote.</summary>
    internal bool Superseded { get; init; }
}

/// <summary>One retained entry of the workspace journal: from the legacy journal, or contributed by a source in the workspace lane.</summary>
internal sealed class LegacyWorkspaceWindowEntry(RecentChange? legacy, ContributedChange? contributed)
{
    internal RecentChange? Legacy { get; } = legacy;

    internal ContributedChange? Contributed { get; } = contributed;

    internal long Id => Legacy?.Id ?? Contributed!.Id;

    internal DateTimeOffset At => Legacy?.At ?? Contributed!.At;

    internal Guid? BulkGroupId => Legacy is not null ? Legacy.BulkGroupId : Contributed!.BulkGroupId;

    /// <summary>Gets the bulk edit this entry is the marker of, when it is one: the legacy marker, or the one the seam's own source contributes.</summary>
    internal BulkMarker? Marker => Legacy is not null
        ? Legacy.Bulk is { } saved ? new BulkMarker(Legacy.Id, Legacy.At, Legacy.Undone, new(saved.GroupId, saved.ChangeCount, saved.StreamIds)) : null
        : Contributed!.Bulk is { } group ? new BulkMarker(Contributed.Id, Contributed.At, Contributed.Undone, group) : null;

    /// <summary>Gets a value indicating whether a later change of the workspace journal touches what this contributed change wrote.</summary>
    internal bool Superseded { get; init; }
}

/// <summary>
/// The rules that decide which changes Recent changes lists, in one place for the list and for undo: only the
/// workspace's own streams, the newest <see cref="RecentChangeLimits.MaximumStreamEntries"/> entries of each stream across the legacy
/// journal and the contributed entries, the newest <see cref="RecentChangeLimits.MaximumWorkspaceEntries"/> of the workspace journal
/// across its legacy entries and those contributed in the workspace lane, bulk members hidden, the 7-day window and at
/// most <see cref="RecentChangeRow.MaximumRows"/> rows, newest first. The legacy entries of the kinds a source replaces
/// are dropped from both journals so a change is never listed twice. With no source the result is the legacy list, unchanged.
/// </summary>
internal static class LegacyRecentChangeWindow
{
    internal static readonly IReadOnlySet<RecentChangeKind> NoKinds = new HashSet<RecentChangeKind>();

    /// <summary>The legacy kinds the sources serve.</summary>
    /// <param name="sources">The sources.</param>
    /// <returns>The kinds whose legacy entries are not listed.</returns>
    internal static IReadOnlySet<RecentChangeKind> ReplacedBy(IEnumerable<IRecentChangeSource>? sources)
    {
        var kinds = sources?.SelectMany(source => source.ReplacesLegacyKinds).ToHashSet();
        return kinds is { Count: > 0 } ? kinds : NoKinds;
    }

    /// <summary>A source's change in the source's lane. The source says its lane once; its changes need not repeat it.</summary>
    /// <param name="source">The source.</param>
    /// <param name="change">One of its changes.</param>
    /// <returns>The change, in the lane of its source.</returns>
    internal static ContributedChange InLane(IRecentChangeSource source, ContributedChange change) =>
        change.Lane == source.Lane ? change : change with { Lane = source.Lane };

    /// <summary>
    /// The entries kept in the workspace journal: the newest <see cref="RecentChangeLimits.MaximumWorkspaceEntries"/> of its legacy
    /// ones that no source replaces and those contributed in the workspace lane on the workspace stream. The order is
    /// the legacy journal's, then the contributed entries'; nothing is sorted.
    /// </summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="changes">The workspace's legacy journal.</param>
    /// <param name="contributed">The contributed changes; those of the stream lane are ignored.</param>
    /// <param name="replaced">The legacy kinds a source replaces.</param>
    /// <returns>The entries kept.</returns>
    internal static IReadOnlyList<LegacyWorkspaceWindowEntry> WorkspaceJournal(
        WorkspaceId workspaceId, RecentChanges? changes, IEnumerable<ContributedChange> contributed, IReadOnlySet<RecentChangeKind> replaced)
    {
        var legacy = (changes?.Entries ?? [])
            .Where(entry => !replaced.Contains(entry.Kind))
            .Select(entry => new LegacyWorkspaceWindowEntry(entry, null));
        ContributedChange[] own = [.. contributed.Where(change => IsOnWorkspace(change, workspaceId))];
        var touched = (changes?.Entries ?? []).Select(entry => (entry.Id, Open: entry is { Undone: false, UndoOf: null }, (IEnumerable<string>)entry.Touches));
        LegacyWorkspaceWindowEntry[] extra = [.. own.Select(change => new LegacyWorkspaceWindowEntry(null, change) { Superseded = IsSuperseded(change, touched, own) })];
        LegacyWorkspaceWindowEntry[] all = [.. legacy, .. extra];
        if (extra.Length == 0) return all;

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

    // The legacy rule of both journals: a later entry that is neither undone nor the result of an undo and touches a part
    // this change wrote. The legacy journal still records the kinds a source replaces, so its entries stand for those too;
    // the contributed changes of the same journal are looked at as well, for the kinds the legacy journal never recorded.
    static bool IsSuperseded(
        ContributedChange change, IEnumerable<(long Id, bool Open, IEnumerable<string> Touches)> legacy, IEnumerable<ContributedChange> contributed) =>
        change.Touches is { Count: > 0 } touches &&
        (legacy.Any(later => later.Id > change.Id && later.Open && later.Touches.Intersect(touches).Any()) ||
         contributed.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null, Touches: not null } && later.Touches.Intersect(touches).Any()));

    /// <summary>
    /// Whether a contributed change is one of the workspace journal's: it is in the workspace lane, on the workspace's
    /// own stream, and names no other workspace. Like the legacy journal, it is listed without asking what the workspace holds.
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
    /// The entries kept on the workspace's streams. A stream's entries are the newest <see cref="RecentChangeLimits.MaximumStreamEntries"/>
    /// of its legacy ones that no source replaces and its contributed ones of the stream lane. The order is the legacy journals', then the
    /// contributed entries'; nothing is sorted, so rows of equal ID keep the order they always had.
    /// </summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="journals">The legacy stream journals.</param>
    /// <param name="contributed">The contributed changes.</param>
    /// <param name="replaced">The legacy kinds a source replaces.</param>
    /// <returns>The entries kept.</returns>
    internal static IReadOnlyList<LegacyWindowEntry> Streams(
        WorkspaceId workspaceId, WorkspaceContents? contents, IEnumerable<StreamChanges> journals,
        IEnumerable<ContributedChange> contributed, IReadOnlySet<RecentChangeKind> replaced)
    {
        var legacy = journals
            .Where(journal => BelongsTo(journal.Id.Value, journal.WorkspaceId, workspaceId, contents))
            .SelectMany(journal => journal.Entries
                .Where(entry => !replaced.Contains(entry.Kind))
                .Select(entry => new LegacyWindowEntry(journal, entry, null)));
        StreamChanges[] owned = [.. journals.Where(journal => BelongsTo(journal.Id.Value, journal.WorkspaceId, workspaceId, contents))];
        ContributedChange[] own =
        [
            .. contributed.Where(change =>
                change.Lane == RecentChangeLane.Stream && BelongsTo(change.StreamId.Value, change.Workspace, workspaceId, contents))
        ];
        LegacyWindowEntry[] extra =
        [
            .. own.Select(change => new LegacyWindowEntry(null, null, change)
            {
                Superseded = change.Touches is { Count: > 0 } && IsSuperseded(
                    change,
                    owned.Where(journal => journal.Id == change.StreamId).SelectMany(journal => journal.Entries)
                        .Select(entry => (entry.Id, Open: entry is { Undone: false, UndoOf: null }, (IEnumerable<string>)entry.Touches)),
                    own.Where(other => other.StreamId == change.StreamId))
            })
        ];
        LegacyWindowEntry[] all = [.. legacy, .. extra];
        if (extra.Length == 0) return all;

        var kept = all.GroupBy(entry => entry.StreamId.Value)
            .SelectMany(stream => stream.OrderByDescending(entry => entry.Id).Take(RecentChangeLimits.MaximumStreamEntries))
            .ToHashSet(ReferenceEqualityComparer.Instance);
        return [.. all.Where(entry => kept.Contains(entry))];
    }

    /// <summary>The rows of the list.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="changes">The workspace's own journal.</param>
    /// <param name="journals">The legacy stream journals.</param>
    /// <param name="contributed">The contributed changes.</param>
    /// <param name="replaced">The legacy kinds a source replaces.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The changes inside the undo window, newest first.</returns>
    internal static IEnumerable<RecentChangeRow> Rows(
        WorkspaceId workspaceId, RecentChanges? changes, IEnumerable<StreamChanges> journals, IEnumerable<ContributedChange> contributed,
        IReadOnlySet<RecentChangeKind> replaced, WorkspaceContents? contents, DateTimeOffset now)
    {
        if (contents is { IsDeleted: true }) return [];

        var window = Streams(workspaceId, contents, journals, contributed, replaced);
        LegacyWorkspaceWindowEntry[] journal = [.. WorkspaceJournal(workspaceId, changes, contributed, replaced)];
        var onWorkspace = journal
            .Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChangeLimits.UndoWindow)
            .Select(entry => entry.Legacy is { } legacy
                ? RowOf(changes!, legacy, journal, window, now)
                : RowOf(workspaceId, entry, journal, window, now));
        var onStreams = window
            .Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChangeLimits.UndoWindow)
            .Select(entry => RowOf(workspaceId, entry, now));
        return [.. onWorkspace.Concat(onStreams).OrderByDescending(row => row.Id).Take(RecentChangeRow.MaximumRows)];
    }

    static RecentChangeRow RowOf(
        RecentChanges changes, RecentChange entry, IReadOnlyList<LegacyWorkspaceWindowEntry> journal, IReadOnlyList<LegacyWindowEntry> window, DateTimeOffset now) =>
        new(
            entry.Id, changes.Id, entry.At, entry.Kind, entry.GoalId, entry.GoalName,
            entry.Kind == RecentChangeKind.GoalRenamed ? entry.PriorGoals.FirstOrDefault()?.Name : null,
            entry.Bulk?.ChangeCount ?? (entry.Kind == RecentChangeKind.GoalArchived ? entry.PriorGoals.Length : 1),
            entry.OwnerId, entry.ItemId,
            entry.Bulk is { } bulk ? BulkAvailability(entry.Undone, new(bulk.GroupId, bulk.ChangeCount, bulk.StreamIds), journal, window) : changes.AvailabilityOf(entry, now),
            entry.UndoOf, entry.CorrelationId,
            Label: entry.NoteLabel ?? entry.GoalName, OtherCharacterId: entry.OtherCharacterId);

    // A contributed marker of a bulk edit is available by what the list keeps, as the legacy marker is; its source cannot see the members.
    static RecentChangeRow RowOf(
        WorkspaceId workspaceId, LegacyWorkspaceWindowEntry entry, IReadOnlyList<LegacyWorkspaceWindowEntry> journal, IReadOnlyList<LegacyWindowEntry> window, DateTimeOffset now)
    {
        var change = entry.Contributed!;
        var row = RowOf(workspaceId, change, entry.Superseded, now, onStream: false);
        return change.Bulk is { } group ? row with { Undo = BulkAvailability(change.Undone, group, journal, window) } : row;
    }

    // A source that replaces no legacy kind has no kind on the wire; its rows are described by their key. A change of the
    // workspace lane has no stream in its row, as a legacy workspace change has none: undo finds it in the workspace journal.
    static RecentChangeRow RowOf(WorkspaceId workspaceId, ContributedChange change, bool superseded, DateTimeOffset now, bool onStream)
    {
        var details = change.Details;
        return new RecentChangeRow(
            change.Id, workspaceId, change.At, change.LegacyKind ?? default, details?.GoalId, details?.GoalName, details?.PriorGoalName,
            change.Bulk?.ChangeCount ?? details?.GoalCount ?? 1, change.OwnerId, change.ItemId?.Value, AvailabilityOf(change, superseded, now), change.UndoOf, change.CorrelationId,
            onStream ? change.StreamId.Value : (Guid?)null, change.Label, details?.OtherCharacterId, details?.PinnedSection, change.Change.Value);
    }

    static RecentChangeRow RowOf(WorkspaceId workspaceId, LegacyWindowEntry window, DateTimeOffset now)
    {
        if (window.Legacy is { } entry)
        {
            var journal = window.Journal!;
            return new RecentChangeRow(
                entry.Id, workspaceId, entry.At, entry.Kind, null, null, null, 1, entry.OwnerId, entry.ItemId,
                journal.AvailabilityOf(entry, now), entry.UndoOf, entry.CorrelationId, journal.Id.Value, entry.Label, PinnedSection: entry.PinnedSection);
        }

        return RowOf(workspaceId, window.Contributed!, window.Superseded, now, onStream: true);
    }

    // The members of a bulk edit are counted where the list keeps them: the workspace journal's legacy and contributed
    // entries alike, and the entries of the streams the edit named.
    static UndoAvailability BulkAvailability(bool undone, BulkEditGroup group, IReadOnlyList<LegacyWorkspaceWindowEntry> journal, IReadOnlyList<LegacyWindowEntry> window)
    {
        if (undone) return UndoAvailability.Undone;
        var workspaceCount = journal.Count(member => member.BulkGroupId == group.GroupId);
        var streamCount = window.Count(member => member.BulkGroupId == group.GroupId && group.StreamIds.Contains(member.StreamId.Value));
        return workspaceCount + streamCount == group.ChangeCount ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }
}
