using Cratis.Monads;
using ForeverAtlas.Agenda.Timers.Listing;

namespace ForeverAtlas.Agenda.Timers.Removing;

[Command]
public record RemoveCharacterTimer(TimerId TimerId)
{
    public Result<CharacterTimerRemoved, ValidationResult> Handle(CharacterTimer? timer) =>
        timer is null or { IsRemoved: true }
            ? ValidationResult.Error("The timer does not exist.", [nameof(TimerId)])
            : new CharacterTimerRemoved();
}

[EventType("character-timer-removed")]
public record CharacterTimerRemoved;
