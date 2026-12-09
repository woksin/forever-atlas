using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.MailRouting.History;

/// <summary>One retained change to a mail routing rule, with the rule as it was before the change.</summary>
public record MailRoutingRuleEntry(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    MailRoutingRule? Before,
    MailRoutingRuleName? Label,
    CharacterId DestinationId,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null);

/// <summary>
/// The latest changes on a rule's own stream. The fold retains the state before each change, skips identical
/// rules (including equal item lists), and keeps the same per-stream cap as the legacy journal.
/// </summary>
[ReadModel]
public record MailRoutingRuleHistory(MailRoutingRuleId Id, WorkspaceId WorkspaceId, MailRoutingRule? Current, MailRoutingRuleEntry[] Entries)
{
    /// <summary>Entries kept per rule, oldest first.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static MailRoutingRuleHistory? Reduce(MailRoutingRuleDefined defined, MailRoutingRuleHistory? current, EventContext context) =>
        Record(current, context, RecentChangeKind.MailRuleDefined, MailRoutingRule.Reduce(defined, current?.Current, context));

    public static MailRoutingRuleHistory? Reduce(MailRoutingRuleUpdated updated, MailRoutingRuleHistory? current, EventContext context) =>
        Record(current, context, RecentChangeKind.MailRuleUpdated, MailRoutingRule.Reduce(updated, current?.Current));

    public static MailRoutingRuleHistory? Reduce(MailRoutingRuleRemoved removed, MailRoutingRuleHistory? current, EventContext context) =>
        Record(current, context, RecentChangeKind.MailRuleRemoved, MailRoutingRule.Reduce(removed, current?.Current));

    public static MailRoutingRuleHistory? Reduce(MailRoutingRuleRestored restored, MailRoutingRuleHistory? current, EventContext context) =>
        Record(current, context, RecentChangeKind.MailRuleRestored, MailRoutingRule.Reduce(restored, current?.Current, context));

    // Compensation is the adjacent event, even if recording it evicted the original entry.
    public static MailRoutingRuleHistory? Reduce(StreamChangeUndone undone, MailRoutingRuleHistory? current, EventContext context) =>
        current is null ? null : current with
        {
            Entries =
            [
                .. current.Entries.Select(entry =>
                    entry.Id == undone.ChangeId ? entry with { Undone = true }
                    : entry.UndoOf is null && entry.Id == (long)context.SequenceNumber.Value - 1 && entry.Id > undone.ChangeId
                        ? entry with { UndoOf = undone.ChangeId }
                    : entry)
            ]
        };

    // Deleting the workspace removes the recent changes on its streams as well.
    public static MailRoutingRuleHistory? Reduce(WorkspaceItemRemoved removed, MailRoutingRuleHistory? current) => null;
    public static MailRoutingRuleHistory? Reduce(MailRoutingRuleRemovedWithWorkspace removed, MailRoutingRuleHistory? current) => null;

    internal MailRoutingRuleEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>Folds an undo's event as the append will, for later members of the same group.</summary>
    internal MailRoutingRuleHistory After(object appended, EventContext context) => appended switch
    {
        MailRoutingRuleUpdated updated => Reduce(updated, this, context) ?? this,
        MailRoutingRuleRemoved removed => Reduce(removed, this, context) ?? this,
        MailRoutingRuleRestored restored => Reduce(restored, this, context) ?? this,
        StreamChangeUndone undone => Reduce(undone, this, context) ?? this,
        _ => this
    };

    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, MailRoutingRuleChangeSource.KeyOf(entry.Kind), entry.DestinationId, entry.Label?.Value, null,
            entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now), entry.Kind, entry.CorrelationId, entry.BulkGroupId, WorkspaceId,
            Touches: ["rule"]));
    }

    UndoAvailability AvailabilityOf(MailRoutingRuleEntry entry, DateTimeOffset now)
    {
        if (entry.Undone) return UndoAvailability.Undone;
        if (entry.UndoOf is not null || entry.Kind == RecentChangeKind.MailRuleRestored) return UndoAvailability.NotSupported;
        if (now - entry.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > entry.Id && later is { Undone: false, UndoOf: null })
            ? UndoAvailability.Superseded
            : UndoAvailability.Available;
    }

    static MailRoutingRuleHistory? Record(MailRoutingRuleHistory? current, EventContext context, RecentChangeKind kind, MailRoutingRule? after)
    {
        var before = current?.Current;
        if ((after ?? before) is not { } shown || SameRule(before, after)) return current;

        return new(current?.Id ?? shown.Id, current?.WorkspaceId ?? shown.WorkspaceId, after,
        [
            .. (current?.Entries ?? []).Append(new MailRoutingRuleEntry(
                (long)context.SequenceNumber.Value, context.Occurred, kind, before, shown.Name, shown.DestinationId,
                CorrelationId: CorrelationOf(context), BulkGroupId: BulkEditRecorded.GroupOf(context))).TakeLast(MaximumEntries)
        ]);
    }

    static bool SameRule(MailRoutingRule? before, MailRoutingRule? after) =>
        before is not null && after is not null && after with { ItemIds = before.ItemIds } == before && after.ItemIds.SequenceEqual(before.ItemIds);

    static Guid? CorrelationOf(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
