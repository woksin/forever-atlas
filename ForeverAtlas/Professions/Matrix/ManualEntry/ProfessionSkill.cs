namespace ForeverAtlas.Professions.Matrix.ManualEntry;

/// <summary>The current or maximum skill rank of a profession.</summary>
public record ProfessionSkill(int Value) : ConceptAs<int>(Value);
