using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Identity.Restoring;

/// <summary>Brings an archived character back to the roster, Today and the totals (ADR 0160).</summary>
[Command]
public record RestoreCharacter(WorkspaceId WorkspaceId, CharacterId CharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<CharacterRestored, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is null || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }
        if (character.ArchivedAt is null)
        {
            return ValidationResult.Error("This character is not archived.", [nameof(CharacterId)]);
        }

        return new CharacterRestored(WorkspaceId);
    }
}

public class RestoreCharacterValidator : CommandValidator<RestoreCharacter>
{
    public RestoreCharacterValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
    }
}
