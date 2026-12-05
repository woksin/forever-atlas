using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Identity.Archiving;

/// <summary>
/// Archives a character the player no longer plays (ADR 0160): it leaves the roster, Today and the totals. Everything
/// observed for it is kept, later imports still add to it, and <c>RestoreCharacter</c> brings it back.
/// </summary>
[Command]
public record ArchiveCharacter(WorkspaceId WorkspaceId, CharacterId CharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<CharacterArchived, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is null || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }
        if (character.ArchivedAt is not null)
        {
            return ValidationResult.Error("This character is already archived.", [nameof(CharacterId)]);
        }

        return new CharacterArchived(WorkspaceId);
    }
}

public class ArchiveCharacterValidator : CommandValidator<ArchiveCharacter>
{
    public ArchiveCharacterValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
    }
}
