using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Resuming;

[Command]
public record ResumeFarmSession(FarmSessionId SessionId)
{
    public Result<FarmSessionResumed, ValidationResult> Handle(FarmSession? session) =>
        session is { State: FarmSessionState.Paused }
            ? new FarmSessionResumed()
            : ValidationResult.Error("Only a paused session can be resumed.", [nameof(SessionId)]);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-resumed")]
public record FarmSessionResumed;
