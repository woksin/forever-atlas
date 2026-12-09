using Cratis.Monads;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Timers.Removing;

[Command]
public record RemoveCharacterTimer(TimerId TimerId)
{
    public Result<CharacterTimerRemoved, ValidationResult> Handle(CharacterTimer? timer) =>
        timer is null or { IsRemoved: true }
            ? ValidationResult.Error("The timer does not exist.", [nameof(TimerId)])
            : new CharacterTimerRemoved();
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-timer-removed")]
public record CharacterTimerRemoved;
