namespace ForeverAtlas.Workshop.Production.Saving;

/// <summary>The number of crafts requested for a saved production plan.</summary>
public record ProductionQuantity(int Value) : ConceptAs<int>(Value);
