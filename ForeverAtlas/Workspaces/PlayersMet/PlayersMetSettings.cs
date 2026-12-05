namespace ForeverAtlas.Workspaces.PlayersMet;

// These facts deliberately contain no player payload, person key or observation ID.
[EventType("players-met-enabled")]
public record PlayersMetEnabled(DateTimeOffset At);

[EventType("players-met-disabled")]
public record PlayersMetDisabled(DateTimeOffset At, int RemovedCount);

[EventType("players-met-forgotten")]
public record PlayersMetForgotten(DateTimeOffset At, int RemovedCount);

[EventType("players-met-expired")]
public record PlayersMetExpired(DateTimeOffset At, int RemovedCount);

public record PlayersMetConsent(bool Enabled, DateTimeOffset CaptureAfter);
