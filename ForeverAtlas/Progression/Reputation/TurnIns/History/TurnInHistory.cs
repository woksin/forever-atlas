using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Reputation.TurnIns.History;

/// <summary>
/// One retained turn-in recipe change on the workspace stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Faction">The faction the recipe is for.</param>
/// <param name="Before">The recipe before the change, when there was one.</param>
/// <param name="After">The recipe after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record TurnInEntry(
    long Id,
    DateTimeOffset At,
    FactionKey Faction,
    TurnInRecipe? Before,
    TurnInRecipe? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the part of the stream the change involves; a later change to the same part makes this one stale.</summary>
    internal string Touches => $"reputation-turn-in:{Faction.Value}";

    /// <summary>Gets the recipe the row is about: the one the change left, or the one it removed.</summary>
    internal TurnInRecipe? Recipe => After ?? Before;
}

/// <summary>
/// The latest turn-in recipe changes on the workspace stream, with the recipes they left. Like the stream journal it
/// replaces for these rows, it is a reducer because each entry records the recipe before the change. It keeps the
/// newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed
/// are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The recipes as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record TurnInHistory(WorkspaceId Id, TurnInRecipeBook? Book, TurnInEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static TurnInHistory Reduce(ReputationTurnInSaved saved, TurnInHistory? current, EventContext context) =>
        Record(current, saved.WorkspaceId, saved.Recipe.FactionId, TurnInRecipeBook.Reduce(saved, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static TurnInHistory Reduce(ReputationTurnInRemoved removed, TurnInHistory? current, EventContext context) =>
        Record(current, removed.WorkspaceId, removed.FactionId, TurnInRecipeBook.Reduce(removed, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static TurnInHistory? Reduce(StreamChangeUndone undone, TurnInHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static TurnInHistory? Reduce(WorkspaceDeleted deleted, TurnInHistory? current) => null;

    internal TurnInEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal TurnInHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        ReputationTurnInSaved saved => Record(this, saved.WorkspaceId, saved.Recipe.FactionId, TurnInRecipeBook.Reduce(saved, Book), id, at, null, null),
        ReputationTurnInRemoved removed => Record(this, removed.WorkspaceId, removed.FactionId, TurnInRecipeBook.Reduce(removed, Book), id, at, null, null),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal TurnInHistory Undo(long changeId, long markerSequence) => this with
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
    /// Whether the entry can be undone at an instant, by the rules of the stream journal for these rows: not already
    /// undone, not an undo's own entry, within the undo window, and not followed by a later change to the same recipe.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(TurnInEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches == change.Touches)
            ? UndoAvailability.Superseded : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? TurnInChangeSource.Removed : TurnInChangeSource.Saved,
            null, entry.Recipe?.ItemName ?? $"#{entry.Recipe?.ItemId ?? entry.Faction.Value}",
            entry.Recipe?.ItemId is { } item ? new ItemKey(item) : null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.ReputationTurnInRemoved : RecentChangeKind.ReputationTurnInSaved,
            entry.CorrelationId, entry.BulkGroupId, Id));
    }

    // Every save and removal is an entry, as in the stream journal, also when it left the recipe as it was.
    static TurnInHistory Record(
        TurnInHistory? current, WorkspaceId workspace, int factionId, TurnInRecipeBook? book,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        new(workspace, book,
        [
            .. (current?.Entries ?? []).Append(new TurnInEntry(
                entryId, at, factionId, current?.Book?.Find(factionId), book?.Find(factionId), CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
