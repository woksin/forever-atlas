namespace ForeverAtlas.Progression.Training.Assistant;

/// <summary>The observed minimum level required for a trainer service.</summary>
public record TrainingRequirementLevel(int Value) : ConceptAs<int>(Value);
