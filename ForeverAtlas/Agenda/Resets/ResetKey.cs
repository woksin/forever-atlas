namespace ForeverAtlas.Agenda.Resets;

/// <summary>Identifies a regional reset rule.</summary>
public record ResetKey(string Value) : ConceptAs<string>(Value);
