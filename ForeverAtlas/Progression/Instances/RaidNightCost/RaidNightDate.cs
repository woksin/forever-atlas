namespace ForeverAtlas.Progression.Instances.RaidNightCost;

/// <summary>The ISO calendar day of the raid night in the time zone requested by the reader.</summary>
public record RaidNightDate(string Value) : ConceptAs<string>(Value);
