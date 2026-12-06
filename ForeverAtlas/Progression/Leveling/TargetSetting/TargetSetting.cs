using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Queue;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Leveling.TargetSetting;

[Command]
public record SetLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, TargetLevel Level, TargetDate Date, TargetCondition? Expected = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public async Task<Result<LevelingTargetSet[], ValidationResult>> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(WorkspaceId))] LevelingQueueOrder? queue,
        CharacterDirectoryEntry? character, CurrentTarget? previous, IDecisionReads reads)
    {
        if (!WorkspaceContents.OwnsCharacter(workspace, CharacterId) || character is not { RetiredAt: null } ||
            character.WorkspaceId != WorkspaceId || queue?.CharacterIds.Contains(CharacterId) != true)
            return ValidationResult.Error("Choose an active character in this workspace's leveling queue.", [nameof(CharacterId)]);
        if (Expected?.Matches(previous?.Level, previous?.Date) == false)
            return ValidationResult.Error("The target has changed.", [nameof(CharacterId)]);
        if (previous?.Level == Level && previous.Date == Date) return Array.Empty<LevelingTargetSet>();

        // The workspace projection is keyed by payload; it is not a source-scoped decision read.
        // Only a roster large enough to hit the limit needs independent guards on other characters.
        if (previous is null && workspace!.CharacterIds.Length > LevelingTarget.MaximumTargets)
        {
            var count = 0;
            foreach (var owner in workspace.CharacterIds.Where(id => id != CharacterId.Value))
                if ((await reads.Get<CurrentTarget>(owner)).Instance is not null && ++count >= LevelingTarget.MaximumTargets)
                    return ValidationResult.Error("Clear a leveling target before adding another.", [nameof(CharacterId)]);
        }
        return new[] { new LevelingTargetSet(WorkspaceId, Level, Date) };
    }
}

public class SetLevelingTargetValidator : CommandValidator<SetLevelingTarget>
{
    public SetLevelingTargetValidator(TimeProvider clock)
    {
        RuleFor(c => c.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(c => c.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(c => c.Level).Must(level => level?.IsSupported == true);
        RuleFor(c => c.Date).Must(date => date?.IsEditableOn(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)) == true);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("leveling-target-set")]
public record LevelingTargetSet(WorkspaceId WorkspaceId, TargetLevel Level, TargetDate Date);
