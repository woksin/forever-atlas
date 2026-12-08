namespace ForeverAtlas.Workshop.Production;

/// <summary>The player-assigned name of a saved production plan.</summary>
public record ProductionPlanName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator ProductionPlanName(string value) => new(value);
}
