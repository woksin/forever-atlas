using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Leveling.Ordering;

/// <summary>Replaces the workspace's player-chosen leveling order. An empty order clears the queue.</summary>
[Command]
public record SetLevelingQueueOrder(WorkspaceId WorkspaceId, CharacterId[] CharacterIds) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<LevelingQueueOrderSet>, ValidationResult>> Handle(
        [LookUpBy(nameof(WorkspaceId))] LevelingWorkspaceMembership? workspace,
        [LookUpBy(nameof(WorkspaceId))] LevelingTargetQueue? order,
        ICommandPipeline pipeline,
        CancellationToken cancellationToken)
    {
        if (workspace?.IsActive != true)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        // Check each character in the parent's unit before comparing orders, even for an unchanged order.
        foreach (var id in CharacterIds)
        {
            // Below On the child lookup could use stored state instead of refusing the protected read.
            if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
                throw new ProtectedDecisionReadRequiresProtectedCommand();

            var check = await pipeline.Execute(new CheckLevelingQueueCharacter(WorkspaceId, id), cancellationToken);
            if (!check.IsSuccess)
                throw new LevelingQueueCharacterCheckFailed(check);
            if (check.ResponsePayload is not bool active)
                throw new InvalidOperationException("The leveling queue character check did not return a decision.");
            if (!active)
                return ValidationResult.Error("Choose only active characters in this workspace.", [nameof(CharacterIds)]);
        }

        return Result<IEnumerable<LevelingQueueOrderSet>, ValidationResult>.Success(
            CharacterIds.Select(id => id.Value).SequenceEqual(order?.CharacterIds ?? []) ? [] : [new(CharacterIds)]);
    }
}

[Command]
[ProtocolOnly]
internal sealed record CheckLevelingQueueCharacter(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] LevelingCharacterEligibility? character) =>
        character?.IsActiveIn(WorkspaceId) == true;
}

internal sealed class LevelingQueueCharacterCheckFailed(CommandResult result) : Exception("The leveling queue character check failed.")
{
    public CommandResult Result { get; } = result;
}

// Keep pipeline failures on the parent's failure path without changing its response type.
internal sealed class LevelingQueueCharacterCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = context.Type == typeof(SetLevelingQueueOrder) && exception is LevelingQueueCharacterCheckFailed failure
            ? failure.Result
            : null;
        return result is not null;
    }
}

public class SetLevelingQueueOrderValidator : CommandValidator<SetLevelingQueueOrder>
{
    public SetLevelingQueueOrderValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterIds).Must(ids => ids is not null &&
            ids.All(id => id is not null && id != CharacterId.NotSet) && ids.Distinct().Count() == ids.Length)
            .WithMessage("List each chosen character once.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("leveling-queue-order-set")]
public record LevelingQueueOrderSet(CharacterId[] CharacterIds);
