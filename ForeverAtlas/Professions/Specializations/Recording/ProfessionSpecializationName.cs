namespace ForeverAtlas.Professions.Specializations.Recording;

/// <summary>A player-entered profession specialization name.</summary>
public record ProfessionSpecializationName(string Value) : ConceptAs<string>(Value);
