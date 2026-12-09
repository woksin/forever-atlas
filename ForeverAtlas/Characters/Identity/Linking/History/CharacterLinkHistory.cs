using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Identity.Linking.History;

/// <summary>What a retained character link change did.</summary>
public enum CharacterLinkChangeKind
{
    /// <summary>Two roster entries were linked as one character.</summary>
    Linked = 1,

    /// <summary>A link was removed.</summary>
    Unlinked = 2
}

/// <summary>
/// One retained character link change on the workspace stream. <see cref="Id"/> is the sequence number of the event
/// that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did.</param>
/// <param name="AliasCharacterId">The entry whose observations the link routes; the character the row is about.</param>
/// <param name="KeptCharacterId">The entry the alias is, or was, linked to.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
public record CharacterLinkHistoryEntry(
    long Id,
    DateTimeOffset At,
    CharacterLinkChangeKind Kind,
    CharacterId AliasCharacterId,
    CharacterId KeptCharacterId,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null)
{
    /// <summary>Gets the part of the workspace journal the change wrote: the link of its alias.</summary>
    internal string Touch => $"link:{AliasCharacterId.Value:N}";
}

/// <summary>
/// The latest character links made and removed in a workspace. It is a reducer, like the workspace journal it
/// replaces for these rows: the entry an undo wrote is found by its place beside the undo's marker and the newest
/// <see cref="MaximumEntries"/> entries are kept, neither of which a projection can express. It starts from the first
/// event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record CharacterLinkHistory(WorkspaceId Id, CharacterLinkHistoryEntry[] Entries)
{
    /// <summary>Entries kept, as for the workspace journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static CharacterLinkHistory Reduce(CharacterIdentitiesLinked linked, CharacterLinkHistory? current, EventContext context) =>
        (current ?? Empty(context)).Add(Change(context, CharacterLinkChangeKind.Linked, linked.AliasCharacterId, linked.KeptCharacterId));

    public static CharacterLinkHistory Reduce(CharacterIdentitiesUnlinked unlinked, CharacterLinkHistory? current, EventContext context) =>
        (current ?? Empty(context)).Add(Change(context, CharacterLinkChangeKind.Unlinked, unlinked.AliasCharacterId, unlinked.KeptCharacterId));

    // Other slices' markers name changes this model does not hold and find no unlinking beside them.
    public static CharacterLinkHistory? Reduce(ChangeUndone undone, CharacterLinkHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its links; the changes recorded on them go with them.
    public static CharacterLinkHistory? Reduce(WorkspaceDeleted deleted, CharacterLinkHistory? current) => null;

    internal CharacterLinkHistoryEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>Folds one compensating event as the append will, for the later members of an undo group.</summary>
    /// <param name="appended">The event.</param>
    /// <param name="context">A context standing in for the one the event will get.</param>
    /// <returns>The history after the event.</returns>
    internal CharacterLinkHistory After(object appended, EventContext context) =>
        appended is CharacterIdentitiesUnlinked unlinked ? Reduce(unlinked, this, context) : this;

    /// <summary>
    /// Marks the change undone, and the entry the undo wrote as its result. The undo appends the unlinking on the
    /// workspace stream, then the release of the alias on the alias's own stream, then the marker; so the unlinking
    /// is two sequence numbers before the marker. An entry directly before the marker is taken as well, which is where
    /// every other compensation of the workspace journal is. As in the workspace journal, only an entry that is newer
    /// than the change and not yet the result of an undo is tagged, also when the undone change is no longer kept.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal CharacterLinkHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : IsCompensation(entry, markerSequence) && entry.Id > changeId && entry.UndoOf is null ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the workspace journal's rules for a link: not already undone,
    /// not an undo's own entry or a removed link, within the undo window and not followed by a later change to the
    /// same alias. Whether the link still stands is read from the workspace when the undo is decided.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(CharacterLinkHistoryEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || change.Kind != CharacterLinkChangeKind.Linked) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touch == change.Touch)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>
    /// Decides the undo of a link that is available: the unlinking on the workspace stream and, as
    /// <c>UnlinkCharacterIdentities</c> does, the release of the alias on its own stream. The link is undone only
    /// while it stands as the change made it. What imports recorded on the kept character while it stood stays there.
    /// </summary>
    /// <param name="change">The link to undo.</param>
    /// <param name="routes">The links of the workspace as they stand.</param>
    /// <returns>The events, or the refusal.</returns>
    internal (IEnumerable<EventForEventSourceId> Events, RecentChangeRefusal? Refusal) DecideUndo(
        CharacterLinkHistoryEntry change, IEnumerable<CharacterIdentityRoute> routes)
    {
        var (alias, kept) = (change.AliasCharacterId, change.KeptCharacterId);
        if (!routes.Any(route => route.AliasCharacterId == alias.Value && route.KeptCharacterId == kept.Value))
            return ([], new RecentChangeRefusal("That link no longer stands."));

        return (
        [
            new EventForEventSourceId(Id, new CharacterIdentitiesUnlinked(kept, alias)),
            new EventForEventSourceId(alias, new CharacterIdentityReleased(Id, kept))
        ], null);
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, CharacterLinkChangeSource.KeyOf(entry.Kind), entry.AliasCharacterId, null, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), CharacterLinkChangeSource.LegacyKindOf(entry.Kind), entry.CorrelationId, null, Id,
            new RecentChangeRowDetails(OtherCharacterId: entry.KeptCharacterId),
            Refusals: RecentChangeRefusals.GoalsAndWantedItems, Touches: [entry.Touch]));
    }

    // The release of the alias is on another stream, so it takes the sequence number between the unlinking and the marker.
    static bool IsCompensation(CharacterLinkHistoryEntry entry, long markerSequence) =>
        entry.Id == markerSequence - 1 || (entry.Kind == CharacterLinkChangeKind.Unlinked && entry.Id == markerSequence - 2);

    CharacterLinkHistory Add(CharacterLinkHistoryEntry change) => this with { Entries = [.. Entries.Append(change).TakeLast(MaximumEntries)] };

    static CharacterLinkHistoryEntry Change(EventContext context, CharacterLinkChangeKind kind, CharacterId aliasId, CharacterId keptId) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, aliasId, keptId, CorrelationId: Correlation(context));

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;

    static CharacterLinkHistory Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), []);
}
