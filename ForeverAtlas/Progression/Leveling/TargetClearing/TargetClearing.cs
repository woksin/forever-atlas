using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Leveling.TargetClearing;

[Command]
public record ClearLevelingTarget(WorkspaceId WorkspaceId, CharacterId CharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<LevelingTargetCleared[], ValidationResult>> Handle(WorkspaceContents? workspace, LevelingTargetBook? targets, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (CharacterId is null || CharacterId == CharacterId.NotSet ||
            (await reads.Get<CharacterDirectoryEntry>(CharacterId.Value)).Instance is not { RetiredAt: null } character || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        return targets?.Find(CharacterId) is null ? Array.Empty<LevelingTargetCleared>() : new[] { new LevelingTargetCleared(WorkspaceId, CharacterId) };
    }
}

[EventType("leveling-target-cleared")]
public record LevelingTargetCleared(WorkspaceId WorkspaceId, CharacterId CharacterId);
