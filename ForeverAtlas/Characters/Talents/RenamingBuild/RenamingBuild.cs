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

namespace ForeverAtlas.Characters.Talents.RenamingBuild;

[Command]
public record RenameTalentBuild(WorkspaceId WorkspaceId, CharacterId CharacterId, TalentBuildId BuildId, TalentBuildName Name) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<TalentBuildRenamed>, ValidationResult> Handle(CharacterDetail? character,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, CharacterTalentPlans? plans)
    {
        if (!TalentBuildCharacter.IsActive(WorkspaceId, CharacterId, character, workspace))
            return ValidationResult.Error(TalentBuildCharacter.NotAvailable, [nameof(CharacterId)]);
        if (plans?.Find(BuildId) is not { } build)
            return ValidationResult.Error(TalentBuildCharacter.BuildNotFound, [nameof(BuildId)]);

        TalentBuildName name = new(Name.Value.Trim());
        return Result<IEnumerable<TalentBuildRenamed>, ValidationResult>.Success(name == build.Name ? [] : [new(WorkspaceId, BuildId, name)]);
    }
}

public class RenameTalentBuildValidator : CommandValidator<RenameTalentBuild>
{
    public RenameTalentBuildValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<TalentBuildId>(command => command.BuildId).NotNull().Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor<TalentBuildName>(command => command.Name).Must(TalentBuildName.IsValid);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("talent-build-renamed")]
public record TalentBuildRenamed(WorkspaceId WorkspaceId, TalentBuildId BuildId, TalentBuildName Name);
