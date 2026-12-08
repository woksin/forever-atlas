// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Settings.SetupVault.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Settings.SetupVault.History;

/// <summary>The name the player gave an addon setup, as Recent changes shows it.</summary>
/// <param name="Value">The name.</param>
public record AddonSetupName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator AddonSetupName(string value) => new(value);
}

/// <summary>
/// One retained addon setup change on the workspace stream. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes. The revisions point to the vault events; the entry never holds
/// the import string or any other detail of the setup.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="EntryId">The vault entry that changed.</param>
/// <param name="Name">The name of the setup when it changed.</param>
/// <param name="Before">The revision the entry had before the change, when it existed.</param>
/// <param name="After">The revision the change left the entry at; none when the change removed it.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record AddonSetupHistoryEntry(
    long Id,
    DateTimeOffset At,
    AddonSetupEntryId EntryId,
    AddonSetupName Name,
    ulong? Before,
    ulong? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the part of the stream the change involves; a later change to the same part makes this one stale.</summary>
    internal string Touches => $"addon-setup:{EntryId.Value:D}";
}

/// <summary>
/// The latest addon setup changes on the workspace stream. It is a reducer, like the stream journal it replaces for
/// these rows, because it keeps only the newest <see cref="MaximumEntries"/> entries and because the undo marker names
/// the undone entry by its sequence number and the compensation by its place just before the marker, which a
/// declarative projection cannot express. It starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record AddonSetupHistory(WorkspaceId Id, AddonSetupHistoryEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static AddonSetupHistory Reduce(AddonSetupSaved saved, AddonSetupHistory? current, EventContext context) =>
        Record(current, saved.WorkspaceId, saved.EntryId, saved.Details.Name, saved.PreviousRevision, context.SequenceNumber.Value,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static AddonSetupHistory Reduce(AddonSetupRemoved removed, AddonSetupHistory? current, EventContext context) =>
        Record(current, removed.WorkspaceId, removed.EntryId, removed.Name, removed.PreviousRevision, null,
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // Only a restore that reinstates an earlier authored revision is a change of its own; restoring a portable entry is not listed.
    public static AddonSetupHistory? Reduce(AddonSetupRestored restored, AddonSetupHistory? current, EventContext context) =>
        restored.Revision is { } revision
            ? Record(current, restored.WorkspaceId, restored.EntryId, restored.Details.Name, restored.PreviousRevision, revision,
                (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context))
            : current;

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static AddonSetupHistory? Reduce(StreamChangeUndone undone, AddonSetupHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static AddonSetupHistory? Reduce(WorkspaceDeleted deleted, AddonSetupHistory? current) => null;

    internal AddonSetupHistoryEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The ID the entry takes.</param>
    /// <param name="at">When the event is appended.</param>
    /// <returns>The history with the event folded.</returns>
    internal AddonSetupHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        AddonSetupRestored { Revision: { } revision } restored =>
            Record(this, restored.WorkspaceId, restored.EntryId, restored.Details.Name, restored.PreviousRevision, revision, id, at, null, null),
        AddonSetupRemoved removed => Record(this, removed.WorkspaceId, removed.EntryId, removed.Name, removed.PreviousRevision, null, id, at, null, null),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal AddonSetupHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the same vault entry. The undo
    /// itself checks the vault it reads under protection.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(AddonSetupHistoryEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.EntryId == change.EntryId)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? AddonSetupChangeSource.Removed : AddonSetupChangeSource.Saved,
            null, entry.Name.Value, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.AddonSetupRemoved : RecentChangeKind.AddonSetupSaved,
            entry.CorrelationId, entry.BulkGroupId, Id, Touches: [entry.Touches]));
    }

    static AddonSetupHistory Record(
        AddonSetupHistory? current, WorkspaceId workspace, Guid entryId, string name, ulong? before, ulong? after,
        long id, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        new(workspace,
        [
            .. (current?.Entries ?? []).Append(new AddonSetupHistoryEntry(
                id, at, entryId, name, before, after, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
