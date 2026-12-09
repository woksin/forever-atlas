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

namespace ForeverAtlas.Characters.Talents.DeletingBuild;

[Command]
public record DeleteTalentBuild(WorkspaceId WorkspaceId, CharacterId CharacterId, TalentBuildId BuildId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<TalentBuildDeleted, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterTalentPlans? plans)
    {
        if (!TalentBuildCharacter.IsActive(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error(TalentBuildCharacter.NotAvailable, [nameof(CharacterId)]);
        if (plans?.Find(BuildId) is null)
            return ValidationResult.Error(TalentBuildCharacter.BuildNotFound, [nameof(BuildId)]);
        return new TalentBuildDeleted(WorkspaceId, BuildId);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("talent-build-deleted")]
public record TalentBuildDeleted(WorkspaceId WorkspaceId, TalentBuildId BuildId);
