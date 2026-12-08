using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Gold.Reserving;

/// <summary>Sets or clears the gold this character should keep, independent of any gold goal.</summary>
[Command]
public record SetCharacterGoldReserve(WorkspaceId WorkspaceId, CharacterId CharacterId, Copper? ReserveCopper) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<IEnumerable<CharacterGoldReserveSet>, ValidationResult> Handle(CharacterDetail? character)
    {
        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        return Result<IEnumerable<CharacterGoldReserveSet>, ValidationResult>.Success(
            character.GoldReserveCopper == ReserveCopper?.Value ? [] : [new(ReserveCopper?.Value)]);
    }
}

public class SetCharacterGoldReserveValidator : CommandValidator<SetCharacterGoldReserve>
{
    public SetCharacterGoldReserveValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<Copper?>(command => command.ReserveCopper).Must(amount => amount is null || CharacterGoldReserveSet.IsValid(amount.Value))
            .WithMessage("Enter a non-negative reserve with up to nine gold digits and four decimal places, or leave it blank to clear.");
    }
}

/// <summary>The player's reserve in whole copper. Null clears it; zero is an explicit reserve.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-gold-reserve-set")]
public record CharacterGoldReserveSet(long? ReserveCopper)
{
    // Input representation limit, not an in-game cap.
    internal static bool IsValid(long copper) => copper is >= 0 and <= 9_999_999_999_999;
}
