using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Raids.Cancellation;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Progression.Raids.PrepAcknowledgement;
using ForeverAtlas.Progression.Raids.Rescheduling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Raids.Plans;

/// <summary>
/// One raid plan: the current UTC instant, every earlier instant, and the user's checklist acknowledgements.
/// </summary>
[ReadModel]
public record RaidPlan(
    RaidPlanId Id,
    WorkspaceId WorkspaceId,
    ContentKey Content,
    RaidContentName ContentName,
    DateTimeOffset PlannedAt,
    string? TimeZoneId,
    IEnumerable<CharacterId> Characters,
    bool Cancelled,
    RaidPlanCancelReason? CancelReason,
    DateTimeOffset? CancelledAt,
    DateTimeOffset CreatedAt,
    IEnumerable<ScheduleChange> History,
    IEnumerable<PrepAcknowledgementEntry> Acknowledgements,
    GameBuild GameBuild,
    string CatalogVersion)
{
    public static RaidPlan? Reduce(WorkspaceItemRemoved removed, RaidPlan? current) => null;
    public static RaidPlan? Reduce(RaidPlanRemovedWithWorkspace removed, RaidPlan? current) => null;

    public static ISubject<IEnumerable<RaidPlan>> RaidPlansInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<RaidPlan>(plan => plan.WorkspaceId == workspaceId);

    /// <summary>
    /// The plans of a workspace read once, for queries that combine them with other state.
    /// </summary>
    public static async Task<IReadOnlyList<RaidPlan>> In(WorkspaceId workspace, IReadModels rm) =>
        [.. (await rm.GetInstances<RaidPlan>()).Where(plan => plan.WorkspaceId == workspace).OrderBy(plan => plan.PlannedAt).ThenBy(plan => plan.Id.Value)];

    public static async Task<RaidPlan?> RaidPlanById(WorkspaceId workspaceId, RaidPlanId id, IReadModels rm) =>
        await rm.GetInstanceById<RaidPlan>(id.Value) is { } plan && plan.WorkspaceId == workspaceId ? plan : null;

    public static Task<RaidPlan?> RaidPlanByIdInWorkspace(RaidPlanId id, WorkspaceId workspaceId, IReadModels rm) =>
        RaidPlanById(workspaceId, id, rm);

    public static RaidPlan Reduce(RaidPlanCreated created, RaidPlan? current, EventContext context) =>
        current ?? new(
            new RaidPlanId(Guid.Parse(context.EventSourceId.Value)),
            created.WorkspaceId,
            created.Content,
            created.ContentName,
            created.PlannedAt,
            created.TimeZoneId,
            created.Characters,
            false,
            null,
            null,
            context.Occurred,
            [],
            [],
            created.GameBuild,
            created.CatalogVersion);

    public static RaidPlan? Reduce(RaidPlanRescheduled rescheduled, RaidPlan? current, EventContext context) =>
        current is null
            ? null
            : current with
            {
                PlannedAt = rescheduled.PlannedAt,
                TimeZoneId = rescheduled.TimeZoneId,
                History = [.. current.History, new ScheduleChange(current.PlannedAt, current.TimeZoneId, context.Occurred)]
            };

    public static RaidPlan? Reduce(RaidPlanCancelled cancelled, RaidPlan? current, EventContext context) =>
        current is null || current.Cancelled ? current : current with { Cancelled = true, CancelReason = cancelled.Reason, CancelledAt = context.Occurred };

    public static RaidPlan? Reduce(PrepChecklistItemAcknowledged acknowledged, RaidPlan? current, EventContext context)
    {
        if (current is null)
        {
            return null;
        }

        var others = current.Acknowledgements.Where(entry => !(entry.CharacterId == acknowledged.CharacterId && entry.ItemKey == acknowledged.ItemKey));
        return current with
        {
            Acknowledgements = acknowledged.State == PrepAcknowledgementState.Cleared
                ? [.. others]
                : [.. others, new PrepAcknowledgementEntry(acknowledged.CharacterId, acknowledged.ItemKey, acknowledged.State, context.Occurred)]
        };
    }
}

/// <summary>
/// An instant the plan had before it was rescheduled, and when it was replaced.
/// </summary>
public record ScheduleChange(DateTimeOffset PlannedAt, string? TimeZoneId, DateTimeOffset ReplacedAt);

public record PrepAcknowledgementEntry(CharacterId CharacterId, string ItemKey, PrepAcknowledgementState State, DateTimeOffset AcknowledgedAt);
