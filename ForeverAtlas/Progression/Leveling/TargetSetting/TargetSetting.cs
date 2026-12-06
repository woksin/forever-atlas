using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Queue;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Leveling.TargetSetting;

[Command]
public record SetLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, int Level, string Date) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<LevelingTargetSet[], ValidationResult>> Handle(
        WorkspaceContents? workspace, LevelingQueueOrder? queue, LevelingTargetBook? targets, IDecisionReads reads, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        var target = new LevelingTarget(CharacterId, Level, Date);
        if (!target.IsValid() || !target.IsEditableDate(clock.GetUtcNow()))
            return ValidationResult.Error("Enter a supported level and a target date within the next five years.", [nameof(Level), nameof(Date)]);
        if (queue?.CharacterIds.Contains(CharacterId) != true ||
            (await reads.Get<CharacterDirectoryEntry>(CharacterId.Value)).Instance is not { RetiredAt: null } character || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace's leveling queue.", [nameof(CharacterId)]);

        var before = targets?.Find(CharacterId);
        if (before is null && targets?.Entries.Length >= LevelingTarget.MaximumTargets)
            return ValidationResult.Error("Clear a leveling target before adding another.", [nameof(CharacterId)]);
        return before == target ? Array.Empty<LevelingTargetSet>() : new[] { new LevelingTargetSet(WorkspaceId, target) };
    }
}

[EventType("leveling-target-set")]
public record LevelingTargetSet(WorkspaceId WorkspaceId, LevelingTarget Target);
