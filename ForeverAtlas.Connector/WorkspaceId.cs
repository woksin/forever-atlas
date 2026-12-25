namespace ForeverAtlas.Workspaces;

/// <summary>Lets the linked ObservationIdentifier compile here without the app's event-source identity types.</summary>
internal sealed record WorkspaceId(Guid Value);
