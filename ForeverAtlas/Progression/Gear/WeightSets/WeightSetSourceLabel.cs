namespace ForeverAtlas.Progression.Gear.WeightSets;

/// <summary>The label identifying the source of custom stat weights.</summary>
public record WeightSetSourceLabel(string Value) : ConceptAs<string>(Value);
