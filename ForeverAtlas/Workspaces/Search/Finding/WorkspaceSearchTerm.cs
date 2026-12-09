namespace ForeverAtlas.Workspaces.Search.Finding;

/// <summary>The normalized term used for a workspace search.</summary>
public record WorkspaceSearchTerm(string Value) : ConceptAs<string>(Value);
