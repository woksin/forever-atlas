using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Selling.History;

/// <summary>
/// One retained change to the sell settings of a workspace: a keep rule, the auction fee assumptions or a posting rule.
/// <see cref="Id"/> is the sequence number of the event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">The kind of change.</param>
/// <param name="Part">The setting the change touched; a later change to the same part supersedes this one.</param>
/// <param name="ItemId">The item the change is about, when it is about one.</param>
/// <param name="AssumptionsBefore">The auction fee assumptions before the change, when it changed them and there were any.</param>
/// <param name="RuleBefore">The posting rule of the scope before the change, when it changed one and there was one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record SellSettingsEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    string Part,
    int? ItemId,
    AuctionFeeAssumptions? AssumptionsBefore = null,
    PostingRule? RuleBefore = null,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes to the keep rules, auction fee assumptions and posting rules on the sell preferences stream of a
/// workspace, with the settings they left. It is a reducer because each entry records the setting before the change.
/// It keeps the newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this
/// model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The sell preferences stream of the workspace.</param>
/// <param name="KeepItemIds">The kept items as the entries left them, in ascending order when one was added last.</param>
/// <param name="AuctionAssumptions">The auction fee assumptions as the entries left them.</param>
/// <param name="PostingRules">The posting rules as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record SellSettingsHistory(
    SellPreferencesId Id, int[] KeepItemIds, AuctionFeeAssumptions? AuctionAssumptions, PostingRule[] PostingRules, SellSettingsEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    internal const string AssumptionsPart = "auction-fee-assumptions";

    // Saving a setting that already stands records an event but changes nothing, so it is not listed.
    public static SellSettingsHistory? Reduce(SellKeepItemChanged changed, SellSettingsHistory? current, EventContext context) =>
        Fold(current, changed, Stream(context), Stamp.Of(context));

    public static SellSettingsHistory? Reduce(AuctionFeeAssumptionsSet set, SellSettingsHistory? current, EventContext context) =>
        Fold(current, set, Stream(context), Stamp.Of(context));

    public static SellSettingsHistory? Reduce(AuctionFeeAssumptionsCleared cleared, SellSettingsHistory? current, EventContext context) =>
        Fold(current, cleared, Stream(context), Stamp.Of(context));

    public static SellSettingsHistory? Reduce(AuctionPostingRuleSet set, SellSettingsHistory? current, EventContext context) =>
        Fold(current, set, Stream(context), Stamp.Of(context));

    public static SellSettingsHistory? Reduce(AuctionPostingRuleRemoved removed, SellSettingsHistory? current, EventContext context) =>
        Fold(current, removed, Stream(context), Stamp.Of(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static SellSettingsHistory? Reduce(StreamChangeUndone undone, SellSettingsHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static SellSettingsHistory? Reduce(WorkspaceItemRemoved removed, SellSettingsHistory? current) => null;
    public static SellSettingsHistory? Reduce(SellPreferencesRemovedWithWorkspace removed, SellSettingsHistory? current) => null;

    internal SellSettingsEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal SellSettingsHistory After(object appended, long id, DateTimeOffset at) => Fold(this, appended, Id, new(id, at, null, null)) ?? this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal SellSettingsHistory Undo(long changeId, long markerSequence) => this with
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
    /// undo's own entry, within the undo window, and not followed by a later change to the same setting.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(SellSettingsEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Part == change.Part)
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
            stream, entry.Id, entry.At, SellSettingsChangeSource.KeyOf(entry.Kind), null, null, entry.ItemId is { } item ? new ItemKey(item) : null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), entry.Kind,
            entry.CorrelationId, entry.BulkGroupId, workspace));
    }

    static SellSettingsHistory? Fold(SellSettingsHistory? current, object appended, SellPreferencesId stream, Stamp stamp)
    {
        var state = current ?? new(stream, [], null, [], []);
        switch (appended)
        {
            case SellKeepItemChanged changed when state.KeepItemIds.Contains(changed.ItemId) != changed.Keep:
                int[] kept = [.. changed.Keep ? state.KeepItemIds.Append(changed.ItemId).Order() : state.KeepItemIds.Where(id => id != changed.ItemId)];
                return (state with { KeepItemIds = kept }).With(stamp.Entry(
                    changed.Keep ? RecentChangeKind.SellKeepAdded : RecentChangeKind.SellKeepRemoved, $"keep:{changed.ItemId}", changed.ItemId));
            case AuctionFeeAssumptionsSet set: return state.Assumed(set.Assumptions, stamp) ?? current;
            case AuctionFeeAssumptionsCleared: return state.Assumed(null, stamp) ?? current;
            case AuctionPostingRuleSet set: return state.Ruled(set.Rule.Scope, set.Rule, stamp) ?? current;
            case AuctionPostingRuleRemoved removed: return state.Ruled(removed.Scope, null, stamp) ?? current;
            default: return current;
        }
    }

    static SellPreferencesId Stream(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));

    SellSettingsHistory? Assumed(AuctionFeeAssumptions? after, Stamp stamp) => AuctionAssumptions == after
        ? null
        : (this with { AuctionAssumptions = after }).With(
            stamp.Entry(RecentChangeKind.AuctionFeeAssumptionsChanged, AssumptionsPart, null) with { AssumptionsBefore = AuctionAssumptions });

    SellSettingsHistory? Ruled(PostingRuleScope scope, PostingRule? after, Stamp stamp)
    {
        var before = PostingRules.FirstOrDefault(rule => rule.Scope == scope);
        return before == after
            ? null
            : (this with { PostingRules = SellPreferences.WithRule(PostingRules, scope, after) }).With(
                stamp.Entry(RecentChangeKind.AuctionPostingRuleChanged, scope.Key(), scope.ItemId) with { RuleBefore = before });
    }

    SellSettingsHistory With(SellSettingsEntry entry) => this with { Entries = [.. Entries.Append(entry).TakeLast(MaximumEntries)] };

    // What every entry of one event carries.
    readonly record struct Stamp(long Id, DateTimeOffset At, Guid? CorrelationId, Guid? BulkGroupId)
    {
        internal static Stamp Of(EventContext context) => new(
            (long)context.SequenceNumber.Value, context.Occurred,
            context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null, BulkEditRecorded.GroupOf(context));

        internal SellSettingsEntry Entry(RecentChangeKind kind, string part, int? itemId) =>
            new(Id, At, kind, part, itemId, CorrelationId: CorrelationId, BulkGroupId: BulkGroupId);
    }
}
