using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling.TargetSetting;

[Command]
public record SetLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, TargetLevel Level, TargetDateInput Date, TargetCondition? Expected = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    // These are execution decisions, not validate-only field rules.
    public Result<LevelingTarget, ValidationResult> Provide(
        [LookUpBy(nameof(WorkspaceId))] LevelingWorkspaceMembership? workspace, TimeProvider clock)
    {
        if (workspace is not { IsActive: true } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (CharacterId is null || CharacterId == CharacterId.NotSet || Level is not { IsSupported: true } ||
            !TargetDate.TryParse(Date?.Value, out var date) || !date.IsEditableOn(DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime)))
            return ValidationResult.Error("Enter a supported level and a target date within the next five years.", [nameof(Level), nameof(Date)]);

        return new LevelingTarget(CharacterId, Level, date);
    }

    public async Task<Result<LevelingTargetSet[], ValidationResult>> Handle(
        LevelingTarget target,
        [LookUpBy(nameof(WorkspaceId))] LevelingTargetQueue? queue,
        [LookUpBy(nameof(WorkspaceId))] LevelingTargetState? targets,
        ICommandPipeline pipeline,
        CancellationToken cancellationToken)
    {
        if (queue?.Contains(CharacterId) != true ||
            !await new CheckLevelingTargetCharacter(WorkspaceId, CharacterId).IsActive(pipeline, cancellationToken))
            return ValidationResult.Error("Choose an active character in this workspace's leveling queue.", [nameof(CharacterId)]);

        var previous = targets?.Find(CharacterId);
        if (Expected?.Matches(previous?.Level, previous?.Date) == false)
            return ValidationResult.Error("The target has changed.", [nameof(CharacterId)]);
        if (previous is null && targets?.Count >= LevelingTarget.MaximumTargets)
            return ValidationResult.Error("Clear a leveling target before adding another.", [nameof(CharacterId)]);
        return previous == target ? Array.Empty<LevelingTargetSet>() : new[] { new LevelingTargetSet(WorkspaceId, StoredLevelingTarget.From(target)) };
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("leveling-target-set")]
public record LevelingTargetSet(WorkspaceId WorkspaceId, StoredLevelingTarget Target);
