using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling.TargetClearing;

[Command]
public record ClearLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, TargetCondition? Expected = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<LevelingTargetCleared[], ValidationResult>> Handle(
        [LookUpBy(nameof(WorkspaceId))] LevelingWorkspaceMembership? workspace,
        [LookUpBy(nameof(WorkspaceId))] LevelingTargetState? targets,
        ICommandPipeline pipeline,
        CancellationToken cancellationToken)
    {
        if (workspace is not { IsActive: true } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (!await new CheckLevelingTargetCharacter(WorkspaceId, CharacterId).IsActive(pipeline, cancellationToken))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        var previous = targets?.Find(CharacterId);
        if (Expected?.Matches(previous?.Level, previous?.Date) == false)
            return ValidationResult.Error("The target has changed.", [nameof(CharacterId)]);
        return previous is null ? Array.Empty<LevelingTargetCleared>() : new[] { new LevelingTargetCleared(WorkspaceId, CharacterId) };
    }
}

public class ClearLevelingTargetValidator : CommandValidator<ClearLevelingTarget>
{
    public ClearLevelingTargetValidator()
    {
        RuleFor<CharacterId>(command => command.CharacterId).Must(id => id is not null && id != CharacterId.NotSet)
            .WithMessage("Choose an active character in this workspace.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("leveling-target-cleared")]
public record LevelingTargetCleared(WorkspaceId WorkspaceId, CharacterId CharacterId);
