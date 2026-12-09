namespace ForeverAtlas.Agenda.PlaySessions;

/// <summary>Identifies the play-session observation stream, not its owning character.</summary>
public record PlayObservationId(Guid Value) : EventSourceId<Guid>(Value);
