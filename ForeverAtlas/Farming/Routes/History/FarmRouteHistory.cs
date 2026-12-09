using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Routes.History;

/// <summary>
/// One retained change of an authored farm route's current version on the workspace stream. <see cref="Id"/> is the
/// sequence number of the event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="RouteId">The route whose current version changed.</param>
/// <param name="Before">The version to put back when the change is undone, when there is one.</param>
/// <param name="After">The version that became current, when there is one.</param>
/// <param name="RouteName">The name of the route as the saved version gave it; a restored version records none.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record FarmRouteVersionEntry(
    long Id,
    DateTimeOffset At,
    FarmRouteId RouteId,
    FarmRouteVersionId? Before,
    FarmRouteVersionId? After,
    FarmRouteName? RouteName,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes of the authored farm routes' current versions on the workspace stream. Like the stream journal it
/// replaces for these rows, it is a reducer: an undo marker tags the entry appended just before it, a restored version
/// is only recorded once the stream has a history, and only the newest <see cref="MaximumEntries"/> entries are kept.
/// It starts from the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record FarmRouteHistory(WorkspaceId Id, FarmRouteVersionEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static FarmRouteHistory Reduce(FarmRouteVersionSaved saved, FarmRouteHistory? current, EventContext context) =>
        (current ?? new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [])).Record(
            (long)context.SequenceNumber.Value, context.Occurred, saved.RouteId, saved.PreviousVersionId, saved.Version.Id,
            new FarmRouteName(saved.Version.Definition.Name), Correlation(context), BulkEditRecorded.GroupOf(context));

    public static FarmRouteHistory? Reduce(FarmRouteCurrentVersionRestored restored, FarmRouteHistory? current, EventContext context) =>
        current?.Record(
            (long)context.SequenceNumber.Value, context.Occurred, restored.RouteId, null, restored.VersionId, null,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static FarmRouteHistory? Reduce(StreamChangeUndone undone, FarmRouteHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static FarmRouteHistory? Reduce(WorkspaceDeleted deleted, FarmRouteHistory? current) => null;

    internal FarmRouteVersionEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history with the event folded.</returns>
    internal FarmRouteHistory After(object appended, long id, DateTimeOffset at) => appended is FarmRouteCurrentVersionRestored restored
        ? Record(id, at, restored.RouteId, null, restored.VersionId, null, null, null)
        : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal FarmRouteHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the same route.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(FarmRouteVersionEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.RouteId == change.RouteId)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, FarmRouteChangeSource.VersionChanged, null, entry.RouteName?.Value, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), RecentChangeKind.FarmRouteVersionChanged, entry.CorrelationId, entry.BulkGroupId, Id));
    }

    FarmRouteHistory Record(
        long id, DateTimeOffset at, Guid routeId, Guid? before, Guid? after, FarmRouteName? routeName, Guid? correlationId, Guid? bulkGroupId) => this with
        {
            Entries =
            [
                .. Entries.Append(new FarmRouteVersionEntry(id, at, new FarmRouteId(routeId.ToString("D")), Version(before), Version(after), routeName,
                    CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]
        };

    static FarmRouteVersionId? Version(Guid? id) => id is { } version ? new FarmRouteVersionId(version) : null;

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
