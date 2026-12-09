using ForeverAtlas.Workshop.Production.Archiving;
using ForeverAtlas.Workshop.Production.Recomputing;
using ForeverAtlas.Workshop.Production.Renaming;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workshop.Production.Listing;

[ReadModel]
public record SavedPlan(
    PlanId Id,
    WorkspaceId WorkspaceId,
    ProductionPlanName Name,
    PlanSnapshot Snapshot,
    Guid Revision,
    string Fingerprint,
    int[] CompletedSteps,
    DateTimeOffset SnapshotAt,
    bool IsArchived)
{
    /// <summary>Inputs for this revision, or null if it predates step input recording.</summary>
    public PlanStepInput[]? StepInputs { get; init; }

    /// <summary>
    /// The snapshot was restored from a workspace export and has not been recomputed since (ADR 0200). Its prices and
    /// holdings are as old as <see cref="SnapshotAt"/> and describe the workspace the plan came from.
    /// </summary>
    public bool IsRestored { get; init; }

    public static ISubject<IEnumerable<SavedPlan>> SavedPlansInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<SavedPlan>(plan => plan.WorkspaceId == workspaceId);

    public static ISubject<IEnumerable<SavedPlan>> SavedPlanInWorkspace(WorkspaceId workspaceId, PlanId planId, IReadModels rm) =>
        rm.Observe<SavedPlan>(plan => plan.WorkspaceId == workspaceId && plan.Id == planId);

    public static Task<SavedPlan?> SavedPlanByIdInWorkspace(PlanId id, WorkspaceId workspaceId, IReadModels rm) =>
        FindInWorkspace(workspaceId, id, rm);

    internal static async Task<SavedPlan?> FindInWorkspace(WorkspaceId workspaceId, PlanId planId, IReadModels rm)
    {
        if (workspaceId is null || planId is null || await rm.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false })
        {
            return null;
        }

        return await rm.GetInstanceById<SavedPlan>(planId.Value) is { } plan && plan.WorkspaceId == workspaceId
            ? plan
            : null;
    }

    public static SavedPlan Reduce(PlanSaved saved, SavedPlan? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), saved.WorkspaceId, saved.Name, saved.Snapshot,
            saved.Revision, saved.Fingerprint, [], saved.RestoredSnapshotAt ?? context.Occurred, false)
        {
            IsRestored = saved.RestoredSnapshotAt is not null
        };

    public static SavedPlan? Reduce(PlanRenamed renamed, SavedPlan? current) => current is null ? null : current with { Name = renamed.Name };

    public static SavedPlan? Reduce(PlanRecomputed recomputed, SavedPlan? current, EventContext context) => current is null ? null : current with
    {
        Snapshot = recomputed.Snapshot,
        StepInputs = null,
        IsRestored = false,
        Revision = recomputed.Revision,
        Fingerprint = recomputed.Fingerprint,
        CompletedSteps = [],
        SnapshotAt = context.Occurred
    };

    public static SavedPlan? Reduce(ProductionPlanStepInputsRecorded recorded, SavedPlan? current) => current is null || current.Revision != recorded.Revision
        ? current
        : current with { StepInputs = recorded.Inputs };

    // Step indices address purchases, then transfers, then crafts, in their saved order within this revision.
    public static SavedPlan? Reduce(PlanStepCompleted completed, SavedPlan? current) => current is null || current.Revision != completed.Revision
        ? current
        : current with { CompletedSteps = [.. current.CompletedSteps.Union([completed.StepIndex])] };

    public static SavedPlan? Reduce(PlanStepUncompleted uncompleted, SavedPlan? current) => current is null || current.Revision != uncompleted.Revision
        ? current
        : current with { CompletedSteps = [.. current.CompletedSteps.Where(index => index != uncompleted.StepIndex)] };

    public static SavedPlan? Reduce(PlanArchived archived, SavedPlan? current) => current is null ? null : current with { IsArchived = true };

    public static SavedPlan? Reduce(WorkspaceItemRemoved removed, SavedPlan? current) => null;
    public static SavedPlan? Reduce(PlanRemovedWithWorkspace removed, SavedPlan? current) => null;
}
