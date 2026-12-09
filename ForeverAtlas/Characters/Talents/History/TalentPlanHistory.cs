using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.RenamingBuild;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Talents.History;

/// <summary>
/// One retained talent plan change on a character's stream: a build saved, renamed or deleted, or the target build
/// chosen. <see cref="Id"/> is the sequence number of the event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="BuildId">The build the change is about; none when only the target changed.</param>
/// <param name="Before">The build before the change, when there was one.</param>
/// <param name="After">The build after the change, when there is one.</param>
/// <param name="PriorTarget">The target build before the change.</param>
/// <param name="NextTarget">The target build after the change.</param>
/// <param name="Label">The name of the build the row shows, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record TalentPlanEntry(
    long Id,
    DateTimeOffset At,
    TalentBuildId? BuildId,
    TalentBuild? Before,
    TalentBuild? After,
    TalentBuildId? PriorTarget,
    TalentBuildId? NextTarget,
    TalentBuildName? Label,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest talent plan changes on a character's stream, with the plans they left. It is a reducer, like the stream
/// journal it replaces for these rows, because each entry records the build and target before the change and an event
/// that leaves both as they were records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts
/// from the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="WorkspaceId">The workspace of the plans when the first retained change was made.</param>
/// <param name="Plans">The plans as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record TalentPlanHistory(CharacterId Id, WorkspaceId WorkspaceId, CharacterTalentPlans Plans, TalentPlanEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static TalentPlanHistory? Reduce(TalentBuildSaved saved, TalentPlanHistory? current, EventContext context) =>
        Changed(current, context, saved.Build.Id, CharacterTalentPlans.Reduce(saved, current?.Plans, context));

    public static TalentPlanHistory? Reduce(TalentBuildRenamed renamed, TalentPlanHistory? current, EventContext context) =>
        Changed(current, context, renamed.BuildId, CharacterTalentPlans.Reduce(renamed, current?.Plans));

    public static TalentPlanHistory? Reduce(TalentBuildDeleted deleted, TalentPlanHistory? current, EventContext context) =>
        Changed(current, context, deleted.BuildId, CharacterTalentPlans.Reduce(deleted, current?.Plans));

    public static TalentPlanHistory? Reduce(TalentBuildTargetSet set, TalentPlanHistory? current, EventContext context) =>
        Changed(current, context, null, CharacterTalentPlans.Reduce(set, current?.Plans));

    public static TalentPlanHistory? Reduce(TalentPlanChangeRestored restored, TalentPlanHistory? current, EventContext context) =>
        Changed(current, context, restored.BuildId, CharacterTalentPlans.Reduce(restored, current?.Plans, context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static TalentPlanHistory? Reduce(StreamChangeUndone undone, TalentPlanHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static TalentPlanHistory? Reduce(WorkspaceItemRemoved removed, TalentPlanHistory? current) => null;
    public static TalentPlanHistory? Reduce(CharacterRemovedWithWorkspace removed, TalentPlanHistory? current) => null;

    internal TalentPlanEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds the restore an undo appends as the append will, for the later members of an undo group.
    /// <paramref name="id"/> stands in for the sequence number the event will get.
    /// </summary>
    /// <param name="restored">The compensating event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history as the event leaves it.</returns>
    internal TalentPlanHistory After(TalentPlanChangeRestored restored, long id, DateTimeOffset at) =>
        Record(this, restored.BuildId,
            CharacterTalentPlans.Reduce(restored, Plans, EventContext.EmptyWithEventSourceId(new ChangeStreamId(Id.Value))),
            id, at, null, null) ?? this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal TalentPlanHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the plans. Build and target
    /// changes count as one part, because deleting or undoing one can restore both.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(TalentPlanEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, TalentPlanChangeSource.Changed,
            Id, entry.Label?.Value, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            RecentChangeKind.TalentPlanChanged, entry.CorrelationId, entry.BulkGroupId, WorkspaceId));
    }

    static TalentPlanHistory? Changed(TalentPlanHistory? current, EventContext context, TalentBuildId? id, CharacterTalentPlans? plans) =>
        Record(current, id, plans, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // An event that leaves the build and the target as they were records nothing.
    static TalentPlanHistory? Record(
        TalentPlanHistory? current, TalentBuildId? id, CharacterTalentPlans? plans,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        if (plans is null) return current;
        var prior = current?.Plans;
        var before = prior?.Find(id);
        var after = plans.Find(id);
        if (TalentBuild.Same(before, after) && prior?.TargetBuildId == plans.TargetBuildId) return current;

        var label = after ?? before ?? plans.Find(plans.TargetBuildId) ?? prior?.Find(prior.TargetBuildId);
        return new(plans.Id, current?.WorkspaceId ?? plans.WorkspaceId, plans,
        [
            .. (current?.Entries ?? []).Append(new TalentPlanEntry(
                entryId, at, id, before, after, prior?.TargetBuildId, plans.TargetBuildId, label?.Name,
                CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
