using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.Pausing;

[Command]
public record PauseFarmSession(FarmSessionId SessionId)
{
    public Result<FarmSessionPaused, ValidationResult> Handle(FarmSession? session) =>
        session is { State: FarmSessionState.Active }
            ? new FarmSessionPaused()
            : ValidationResult.Error("Only a running session can be paused.", [nameof(SessionId)]);
}

[EventType("farm-session-paused")]
public record FarmSessionPaused;
