namespace ForeverAtlas.Goals.Opportunities.Planning;

/// <summary>The local ISO calendar day that begins a multi-day plan.</summary>
public record PlanStartDate(string Value) : ConceptAs<string>(Value);
