using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Sessions.History;

/// <summary>What a retained farm session change did.</summary>
public enum FarmSessionChangeKind
{
    NoteAdded = 0,
    NoteRemoved = 1,
    RouteLinked = 2
}

/// <summary>A note as a change added it: its position among the session's notes and the note itself.</summary>
/// <param name="Index">The position the note took.</param>
/// <param name="Note">The note.</param>
public record FarmSessionNoteAddition(int Index, FarmSessionNote Note);

/// <summary>The authored route version a session was linked to before and after a change.</summary>
/// <param name="Before">The version linked before the change, when there was one.</param>
/// <param name="After">The version linked after the change, when there is one.</param>
public record FarmSessionRouteLink(FarmRouteVersionId? Before, FarmRouteVersionId? After);

/// <summary>
/// One retained change on a farm session stream. <see cref="Id"/> is the sequence number of the event that made it, as
/// for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did.</param>
/// <param name="OwnerId">The character the session belonged to when the change was made, when it had one.</param>
/// <param name="NoteText">The text of the note the change added or removed.</param>
/// <param name="Added">The note the change added, with its position.</param>
/// <param name="Link">The route link before and after the change.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record FarmSessionEntry(
    long Id,
    DateTimeOffset At,
    FarmSessionChangeKind Kind,
    CharacterId? OwnerId,
    FarmSessionNoteText? NoteText = null,
    FarmSessionNoteAddition? Added = null,
    FarmSessionRouteLink? Link = null,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets a value indicating whether the change involves the route link; otherwise it involves the notes. A later change to the same part makes this one stale.</summary>
    internal bool TouchesRouteLink => Kind == FarmSessionChangeKind.RouteLinked;

    internal RecentChangeKind LegacyKind => Kind switch
    {
        FarmSessionChangeKind.NoteAdded => RecentChangeKind.FarmSessionNoteAdded,
        FarmSessionChangeKind.NoteRemoved => RecentChangeKind.FarmSessionNoteRemoved,
        _ => RecentChangeKind.FarmSessionRouteChanged
    };

    internal RecentChangeKey Change => Kind switch
    {
        FarmSessionChangeKind.NoteAdded => FarmSessionChangeSource.NoteAdded,
        FarmSessionChangeKind.NoteRemoved => FarmSessionChangeSource.NoteRemoved,
        _ => FarmSessionChangeSource.RouteChanged
    };
}

/// <summary>
/// The latest note and route link changes on one farm session stream, with the notes and the link they left. Like the
/// stream journal it replaces for these rows, it is a reducer: each entry records what was there before the change (the
/// position of an added note, the text of a removed one, the earlier link), an undo marker tags the entry appended just
/// before it, and only the newest <see cref="MaximumEntries"/> entries are kept. It starts from the first event, so
/// rows stored before this model existed are rebuilt from the stream. A sample session keeps no history.
/// </summary>
/// <param name="Id">The session, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace the session belongs to.</param>
/// <param name="OwnerId">The character the session belongs to, when it has one.</param>
/// <param name="Notes">The notes as the entries left them.</param>
/// <param name="LinkedRouteVersion">The route version link as the entries left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record FarmSessionHistory(
    FarmSessionId Id,
    WorkspaceId WorkspaceId,
    CharacterId? OwnerId,
    FarmSessionNote[] Notes,
    FarmRouteVersionId? LinkedRouteVersion,
    FarmSessionEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static FarmSessionHistory? Reduce(FarmSessionStarted started, FarmSessionHistory? current, EventContext context) =>
        started.IsSample
            ? current
            : (current ?? new(new FarmSessionId(Guid.Parse(context.EventSourceId.Value)), started.WorkspaceId, null, [], null, [])) with
            {
                OwnerId = started.CharacterId
            };

    public static FarmSessionHistory? Reduce(FarmSessionNoteAdded added, FarmSessionHistory? current, EventContext context) =>
        current?.NoteAdded(added, Stamp.Of(context));

    public static FarmSessionHistory? Reduce(FarmSessionNoteRemoved removed, FarmSessionHistory? current, EventContext context) =>
        current?.NoteRemoved(removed, Stamp.Of(context));

    public static FarmSessionHistory? Reduce(FarmSessionRouteVersionLinked linked, FarmSessionHistory? current, EventContext context) =>
        current?.RouteLinked(linked, Stamp.Of(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static FarmSessionHistory? Reduce(StreamChangeUndone undone, FarmSessionHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static FarmSessionHistory? Reduce(WorkspaceItemRemoved removed, FarmSessionHistory? current) => null;
    public static FarmSessionHistory? Reduce(FarmSessionRemovedWithWorkspace removed, FarmSessionHistory? current) => null;

    internal FarmSessionEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history with the event folded.</returns>
    internal FarmSessionHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        FarmSessionNoteRemoved removed => NoteRemoved(removed, new(id, at, null, null)),
        FarmSessionRouteVersionLinked linked => RouteLinked(linked, new(id, at, null, null)),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal FarmSessionHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of every stream journal: not already undone, not an
    /// undo's own entry, a kind that has an inverse (a removed note has none), within the undo window, and not followed
    /// by a later change to the same part of the session.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(FarmSessionEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || change.Kind == FarmSessionChangeKind.NoteRemoved) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.TouchesRouteLink == change.TouchesRouteLink)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, entry.Change, entry.OwnerId, entry.NoteText?.Value, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), entry.LegacyKind, entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    FarmSessionHistory NoteAdded(FarmSessionNoteAdded added, Stamp stamp)
    {
        var note = new FarmSessionNote(stamp.At, added.Text);
        return (this with { Notes = [.. Notes, note] }).Record(stamp, FarmSessionChangeKind.NoteAdded,
            new FarmSessionNoteText(added.Text), new FarmSessionNoteAddition(Notes.Length, note), null);
    }

    // A removal that names no note the history holds changes nothing, as in the session itself.
    FarmSessionHistory NoteRemoved(FarmSessionNoteRemoved removed, Stamp stamp) =>
        removed.Index < 0 || removed.Index >= Notes.Length
            ? this
            : (this with { Notes = [.. Notes.Where((_, index) => index != removed.Index)] }).Record(stamp,
                FarmSessionChangeKind.NoteRemoved, new FarmSessionNoteText(Notes[removed.Index].Text), null, null);

    // A session without a character cannot be linked, and linking the version already linked is no change.
    FarmSessionHistory RouteLinked(FarmSessionRouteVersionLinked linked, Stamp stamp)
    {
        var after = linked.RouteVersionId is { } version ? new FarmRouteVersionId(version) : null;
        return OwnerId is null || LinkedRouteVersion == after
            ? this
            : (this with { LinkedRouteVersion = after }).Record(stamp, FarmSessionChangeKind.RouteLinked,
                null, null, new FarmSessionRouteLink(LinkedRouteVersion, after));
    }

    FarmSessionHistory Record(
        Stamp stamp, FarmSessionChangeKind kind, FarmSessionNoteText? noteText,
        FarmSessionNoteAddition? added, FarmSessionRouteLink? link) => this with
        {
            Entries =
            [
                .. Entries.Append(new FarmSessionEntry(stamp.Id, stamp.At, kind, OwnerId, noteText, added, link,
                    CorrelationId: stamp.CorrelationId, BulkGroupId: stamp.BulkGroupId)).TakeLast(MaximumEntries)
            ]
        };

    /// <summary>What an event gives the entry it makes: its sequence number, time, correlation and bulk edit.</summary>
    /// <param name="Id">The sequence number of the event.</param>
    /// <param name="At">When the event occurred.</param>
    /// <param name="CorrelationId">The correlation of the command that appended it.</param>
    /// <param name="BulkGroupId">The bulk edit it belongs to, when it does.</param>
    readonly record struct Stamp(long Id, DateTimeOffset At, Guid? CorrelationId, Guid? BulkGroupId)
    {
        internal static Stamp Of(EventContext context) => new(
            (long)context.SequenceNumber.Value, context.Occurred,
            context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null, BulkEditRecorded.GroupOf(context));
    }
}
