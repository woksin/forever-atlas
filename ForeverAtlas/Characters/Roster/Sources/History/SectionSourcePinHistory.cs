using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Roster.Sources.History;

/// <summary>The source a character section is pinned to.</summary>
/// <param name="Section">The section.</param>
/// <param name="Source">The pinned source.</param>
public record SectionSourcePin(SourcedSection Section, string Source);

/// <summary>
/// One retained change of a section's source pin. <see cref="Id"/> is the sequence number of the event that made it,
/// as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Section">The section whose pin changed.</param>
/// <param name="Before">The pinned source before the change, when one was pinned.</param>
/// <param name="After">The pinned source the change left, when one is pinned.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record SectionSourcePinEntry(
    long Id,
    DateTimeOffset At,
    SourcedSection Section,
    string? Before,
    string? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest source pin changes on a character's stream, with the pins they left. It is a reducer, like the stream
/// journal it replaces for these rows, because each entry records the pin before the change and an event that leaves
/// the pin as it was records nothing. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first
/// event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The character, whose stream the facts are on.</param>
/// <param name="Pins">The pins as the entries left them. A section without a pin is not listed.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record SectionSourcePinHistory(CharacterId Id, SectionSourcePin[] Pins, SectionSourcePinEntry[] Entries) : ICharacterChangeHistory<SectionSourcePinHistory>
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    internal const string PinChanged = "The source pin is no longer as this change left it.";

    public static SectionSourcePinHistory? Reduce(SectionSourcePreferenceSet set, SectionSourcePinHistory? current, EventContext context) =>
        Record(current, new(Guid.Parse(context.EventSourceId.Value)), set, (long)context.SequenceNumber.Value, context.Occurred,
            Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static SectionSourcePinHistory? Reduce(StreamChangeUndone undone, SectionSourcePinHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static SectionSourcePinHistory? Reduce(WorkspaceItemRemoved removed, SectionSourcePinHistory? current) => null;
    public static SectionSourcePinHistory? Reduce(CharacterRemovedWithWorkspace removed, SectionSourcePinHistory? current) => null;

    /// <inheritdoc/>
    IEnumerable<ContributedChange> ICharacterChangeHistory<SectionSourcePinHistory>.ToChanges() => ToChanges();

    /// <inheritdoc/>
    (object? Compensation, RecentChangeRefusal? Refusal) ICharacterChangeHistory<SectionSourcePinHistory>.DecideUndo(
        long changeId, WorkspaceId workspace, CharacterDetail? character) => DecideUndo(changeId, workspace, character);

    /// <inheritdoc/>
    SectionSourcePinHistory ICharacterChangeHistory<SectionSourcePinHistory>.After(object appended, long id, DateTimeOffset at) => After(appended, id, at);

    /// <inheritdoc/>
    SectionSourcePinHistory ICharacterChangeHistory<SectionSourcePinHistory>.Undo(long changeId, long markerSequence) => Undo(changeId, markerSequence);

    internal SectionSourcePinHistory After(object appended, long id, DateTimeOffset at) =>
        appended is SectionSourcePreferenceSet set ? Record(this, Id, set, id, at, null, null) ?? this : this;

    /// <summary>The source the section is pinned to as the entries left it.</summary>
    /// <param name="section">The section.</param>
    /// <returns>The source, or null when none is pinned.</returns>
    internal string? Pinned(SourcedSection section) => Pins.FirstOrDefault(pin => pin.Section == section)?.Source;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal SectionSourcePinHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change of the same section's pin.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(SectionSourcePinEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later.Section == change.Section && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    // The event does not name the workspace; the list places the stream by the character, as it did the journal. The row
    // names the source that was pinned, or the one a cleared pin had.
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, SectionSourcePinChangeSource.KeyOf(entry.Section, entry.After is null), Id, entry.After ?? entry.Before, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.SectionSourcePinCleared : RecentChangeKind.SectionSourcePinned,
            entry.CorrelationId, entry.BulkGroupId));
    }

    /// <summary>
    /// Decides the undo of a pin change as pinning by hand is decided: only for an active character of the workspace,
    /// and only while the section's pin is the one this history left.
    /// </summary>
    /// <param name="changeId">The change.</param>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="character">The character as the command leaves it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal (object? Compensation, RecentChangeRefusal? Refusal) DecideUndo(long changeId, WorkspaceId workspace, CharacterDetail? character)
    {
        if (Entries.FirstOrDefault(entry => entry.Id == changeId) is not { } change) return (null, CharacterChangeRefusals.StateChanged);
        if (!CharacterChangeRefusals.IsActive(character, workspace)) return (null, CharacterChangeRefusals.Retired);
        if (character!.CandidateSources().Pinned(change.Section) != Pinned(change.Section)) return (null, new(PinChanged));

        return (new SectionSourcePreferenceSet(change.Section, change.Before), null);
    }

    // A live command's event names the pin it replaced; that corrects pins set before this history could follow them.
    static SectionSourcePinHistory? Record(
        SectionSourcePinHistory? current, CharacterId character, SectionSourcePreferenceSet set, long entryId, DateTimeOffset at,
        Guid? correlationId, Guid? bulkGroupId)
    {
        var known = current?.Pinned(set.Section);
        var prior = set.Before is { } before ? before.Source : known;
        var state = current;
        if (prior != known) state = (state ?? new(character, [], [])) with { Pins = WithPin(state?.Pins ?? [], set.Section, prior) };
        if (prior == set.Source) return current is null ? null : state;

        return new(character, WithPin(state?.Pins ?? [], set.Section, set.Source),
        [
            .. (state?.Entries ?? []).Append(new SectionSourcePinEntry(
                entryId, at, set.Section, prior, set.Source, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);
    }

    static SectionSourcePin[] WithPin(SectionSourcePin[] pins, SourcedSection section, string? source) =>
        [.. pins.Where(pin => pin.Section != section), .. source is null ? Array.Empty<SectionSourcePin>() : [new SectionSourcePin(section, source)]];

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
