using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Leveling.TargetClearing;

[Command]
public record ClearLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, TargetCondition? Expected = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<LevelingTargetCleared[], ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterDirectoryEntry? character, CurrentTarget? previous)
    {
        if (!WorkspaceContents.OwnsCharacter(workspace, CharacterId) || character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        if (Expected?.Matches(previous?.Level, previous?.Date) == false)
            return ValidationResult.Error("The target has changed.", [nameof(CharacterId)]);
        return previous is null ? Array.Empty<LevelingTargetCleared>() : new[] { new LevelingTargetCleared(WorkspaceId) };
    }
}

public class ClearLevelingTargetValidator : CommandValidator<ClearLevelingTarget>
{
    public ClearLevelingTargetValidator()
    {
        RuleFor(c => c.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(c => c.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("leveling-target-cleared")]
public record LevelingTargetCleared(WorkspaceId WorkspaceId);
