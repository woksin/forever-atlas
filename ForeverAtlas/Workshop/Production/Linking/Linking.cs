using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workshop.Production.Archiving;
using ForeverAtlas.Workshop.Production.Recomputing;
using ForeverAtlas.Workshop.Production.Renaming;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Tracking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workshop.Production.Linking;

/// <summary>Ownership of a saved Workshop plan on its historical plan-ID source.</summary>
[ReadModel]
public record WorkshopPlanLinkEligibility([Key] PlanId Id, WorkspaceId? WorkspaceId);

public class WorkshopPlanLinkEligibilityProjection : IProjectionFor<WorkshopPlanLinkEligibility>
{
    public void Define(IProjectionBuilderFor<WorkshopPlanLinkEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<PlanSaved>(from => from.Set(plan => plan.WorkspaceId).To(saved => saved.WorkspaceId))
        // Metadata keeps the SavedPlan conflict boundary but never establishes ownership, even after removal.
        .From<PlanRenamed>()
        .From<PlanRecomputed>()
        .From<ProductionPlanStepInputsRecorded>()
        .From<PlanStepCompleted>()
        .From<PlanStepUncompleted>()
        .From<PlanArchived>()
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<PlanRemovedWithWorkspace>();
}

[Command, ProtocolOnly]
internal sealed record CheckWorkshopPlanLink(PlanId PlanId, WorkspaceId WorkspaceId)
{
    public bool Handle([LookUpBy(nameof(PlanId))] WorkshopPlanLinkEligibility? plan)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return plan?.WorkspaceId is { } owner && owner == WorkspaceId;
    }

    internal async Task<bool> IsAllowed(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new WorkshopPlanLinkCheckFailed(check);
        }

        return check.Response ?? throw new WorkshopPlanLinkCheckFailed(
            CommandResult.Error(check.CorrelationId, "The Workshop plan link check did not return a decision."));
    }
}

internal sealed class WorkshopPlanLinkCheckFailed(CommandResult result) : Exception("The Workshop plan link check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class WorkshopPlanLinkCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = exception is WorkshopPlanLinkCheckFailed failure ? failure.Result : null;
        if (result is null)
        {
            return false;
        }

        if (result.HasExceptions)
        {
            // Rebuild the error without the nested exception or its response-mapping candidate.
            result = result.IsRetryable
                ? CommandResult.Retryable(context.CorrelationId, exception.Message)
                : CommandResult.Error(context.CorrelationId, exception.Message);
        }

        return true;
    }
}
