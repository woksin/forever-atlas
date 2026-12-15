using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Today.Actions.Adjusting;
using ForeverAtlas.Today.Actions.Bookmarking;
using ForeverAtlas.Today.Actions.Completing;
using ForeverAtlas.Today.Actions.Dismissing;
using ForeverAtlas.Today.Actions.Restoring;
using ForeverAtlas.Today.Actions.Snoozing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Today.Actions.Listing;

/// <summary>
/// What the player did with one suggested activity. Whether a snooze has ended or a completion still applies is
/// decided when the advice is computed, not stored here.
/// </summary>
[ReadModel]
public record ActivityState(
    ActivityStateId Id,
    WorkspaceId WorkspaceId,
    ActivityKey ActivityKey,
    bool IsBookmarked = false,
    bool IsDismissed = false,
    DateTimeOffset? SnoozedUntil = null,
    ActivityOccurrenceKey? CompletedOccurrence = null,
    DateTimeOffset? CompletedAt = null,
    Copper? EnteredOutcomeCopper = null,
    int? DurationMinutes = null)
{
    public ActivityDismissalReason? DismissalReason { get; init; }

    public string? DismissedSuggestionTitle { get; init; }

    public static ActivityState? Reduce(WorkspaceItemRemoved removed, ActivityState? current) => null;
    public static ActivityState? Reduce(ActivityStateRemovedWithWorkspace removed, ActivityState? current) => null;

    public static ISubject<IEnumerable<ActivityState>> ActivityStatesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<ActivityState>(state => state.WorkspaceId == workspaceId);

    public static ActivityState Reduce(ActivityBookmarkSet set, ActivityState? current, EventContext context) =>
        Start(current, context, set.WorkspaceId, set.ActivityKey) with { IsBookmarked = set.IsBookmarked };

    public static ActivityState Reduce(ActivityDismissed dismissed, ActivityState? current, EventContext context) =>
        Start(current, context, dismissed.WorkspaceId, dismissed.ActivityKey) with
        {
            IsDismissed = true,
            DismissalReason = dismissed.Reason,
            DismissedSuggestionTitle = dismissed.SuggestionTitle
        };

    public static ActivityState Reduce(ActivitySnoozed snoozed, ActivityState? current, EventContext context) =>
        Start(current, context, snoozed.WorkspaceId, snoozed.ActivityKey) with { SnoozedUntil = snoozed.Until };

    public static ActivityState Reduce(ActivityCompleted completed, ActivityState? current, EventContext context) =>
        Start(current, context, completed.WorkspaceId, completed.ActivityKey) with
        {
            CompletedOccurrence = completed.OccurrenceKey,
            CompletedAt = context.Occurred,
            EnteredOutcomeCopper = completed.EnteredOutcomeCopper
        };

    public static ActivityState Reduce(ActivityRestored restored, ActivityState? current, EventContext context) =>
        Start(current, context, restored.WorkspaceId, restored.ActivityKey) with
        {
            IsDismissed = false,
            DismissalReason = null,
            DismissedSuggestionTitle = null,
            SnoozedUntil = null,
            CompletedOccurrence = null,
            CompletedAt = null,
            EnteredOutcomeCopper = null
        };

    public static ActivityState Reduce(ActivityDurationSet set, ActivityState? current, EventContext context) =>
        Start(current, context, set.WorkspaceId, set.ActivityKey) with { DurationMinutes = set.Minutes };

    static ActivityState Start(ActivityState? current, EventContext context, WorkspaceId workspaceId, string activityKey) =>
        current ?? new(new ActivityStateId(Guid.Parse(context.EventSourceId.Value)), workspaceId, activityKey);
}
