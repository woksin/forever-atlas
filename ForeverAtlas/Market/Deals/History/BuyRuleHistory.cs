using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Deals.History;

/// <summary>
/// One retained change to a buy rule of a workspace. <see cref="Id"/> is the sequence number of the event that made
/// it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Scope">The scope of the rule that changed.</param>
/// <param name="Before">The rule of the scope before the change, when there was one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record BuyRuleEntry(
    long Id,
    DateTimeOffset At,
    PostingRuleScope Scope,
    BuyRule? Before,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest buy rule changes on the deal preferences stream of a workspace, with the rules they left. It is a reducer
/// because each entry records the rule before the change. It keeps the newest <see cref="MaximumEntries"/> entries and
/// starts from the first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The deal preferences stream of the workspace.</param>
/// <param name="Rules">The buy rules as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record BuyRuleHistory(DealPreferencesId Id, BuyRule[] Rules, BuyRuleEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    // Saving a rule that already stands records an event but changes nothing, so it is not listed.
    public static BuyRuleHistory? Reduce(AuctionBuyRuleSet set, BuyRuleHistory? current, EventContext context) =>
        Record(current, Stream(context), set.Rule.Scope, set.Rule, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static BuyRuleHistory? Reduce(AuctionBuyRuleRemoved removed, BuyRuleHistory? current, EventContext context) =>
        Record(current, Stream(context), removed.Scope, null, (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static BuyRuleHistory? Reduce(StreamChangeUndone undone, BuyRuleHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static BuyRuleHistory? Reduce(WorkspaceItemRemoved removed, BuyRuleHistory? current) => null;
    public static BuyRuleHistory? Reduce(DealPreferencesRemovedWithWorkspace removed, BuyRuleHistory? current) => null;

    internal BuyRuleEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal BuyRuleHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        AuctionBuyRuleSet set => Record(this, Id, set.Rule.Scope, set.Rule, id, at, null, null) ?? this,
        AuctionBuyRuleRemoved removed => Record(this, Id, removed.Scope, null, id, at, null, null) ?? this,
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal BuyRuleHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the rule of the same scope.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(BuyRuleEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Scope == change.Scope)
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists for a workspace.</summary>
    /// <param name="workspace">The workspace the stream belongs to; the events on it do not name it.</param>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges(WorkspaceId workspace)
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, BuyRuleChangeSource.Changed, null, null, entry.Scope.ItemId is { } item ? new ItemKey(item) : null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), RecentChangeKind.AuctionBuyRuleChanged,
            entry.CorrelationId, entry.BulkGroupId, workspace));
    }

    static BuyRuleHistory? Record(
        BuyRuleHistory? current, DealPreferencesId stream, PostingRuleScope scope, BuyRule? after,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId)
    {
        var rules = current?.Rules ?? [];
        var before = rules.FirstOrDefault(rule => rule.Scope == scope);
        if (before == after) return current;

        return new(current?.Id ?? stream, BuyRule.WithRule(rules, scope, after),
            [
                .. (current?.Entries ?? []).Append(new BuyRuleEntry(
                    entryId, at, scope, before, CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
            ]);
    }

    static DealPreferencesId Stream(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
