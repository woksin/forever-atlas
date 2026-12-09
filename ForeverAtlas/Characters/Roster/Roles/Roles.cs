using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Roles;

/// <summary>Replaces the player-assigned roles of one active character (ADR 0169).</summary>
[Command]
public record SetCharacterRoles(WorkspaceId WorkspaceId, CharacterId CharacterId, CharacterRole[] AssignedRoles) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<CharacterRolesSet>, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        var roles = AssignedRoles.Order().ToArray();
        return Result<IEnumerable<CharacterRolesSet>, ValidationResult>.Success(
            roles.SequenceEqual(character.Roles ?? []) ? [] : [new(roles)]);
    }
}

public class SetCharacterRolesValidator : CommandValidator<SetCharacterRoles>
{
    public SetCharacterRolesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.AssignedRoles).Must(CharacterRolesSet.IsValid).WithMessage("Choose only the listed roles, once each.");
    }
}
