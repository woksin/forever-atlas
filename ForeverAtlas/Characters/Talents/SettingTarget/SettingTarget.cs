using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Talents.SettingTarget;

[Command]
public record SetTalentBuildTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, TalentBuildId? BuildId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<TalentBuildTargetSet>, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterTalentPlans? plans)
    {
        if (!TalentBuildCharacter.IsActive(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error(TalentBuildCharacter.NotAvailable, [nameof(CharacterId)]);
        if (BuildId is not null && plans?.Find(BuildId) is null)
            return ValidationResult.Error(TalentBuildCharacter.BuildNotFound, [nameof(BuildId)]);
        return Result<IEnumerable<TalentBuildTargetSet>, ValidationResult>.Success(plans?.TargetBuildId == BuildId ? [] : [new(WorkspaceId, BuildId)]);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("talent-build-target-set")]
public record TalentBuildTargetSet(WorkspaceId WorkspaceId, TalentBuildId? BuildId);
