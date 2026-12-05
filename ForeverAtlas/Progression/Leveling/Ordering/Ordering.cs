using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Queue;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Leveling.Ordering;

/// <summary>Replaces the workspace's player-chosen leveling order. An empty order clears the queue.</summary>
[Command]
public record SetLevelingQueueOrder(WorkspaceId WorkspaceId, CharacterId[] CharacterIds) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<LevelingQueueOrderSet>, ValidationResult>> Handle(
        WorkspaceContents? workspace, LevelingQueueOrder? order, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        foreach (var id in CharacterIds)
        {
            var entry = (await reads.Get<CharacterDirectoryEntry>(id.Value)).Instance;
            if (entry is not { RetiredAt: null } || entry.WorkspaceId != WorkspaceId)
                return ValidationResult.Error("Choose only active characters in this workspace.", [nameof(CharacterIds)]);
        }

        return Result<IEnumerable<LevelingQueueOrderSet>, ValidationResult>.Success(
            CharacterIds.SequenceEqual(order?.CharacterIds ?? []) ? [] : [new(CharacterIds)]);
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

[EventType("leveling-queue-order-set")]
public record LevelingQueueOrderSet(CharacterId[] CharacterIds);
