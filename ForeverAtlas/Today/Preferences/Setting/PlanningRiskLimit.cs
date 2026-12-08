namespace ForeverAtlas.Today.Preferences.Setting;

public record PlanningRiskLimit(double Value) : ConceptAs<double>(Value)
{
    public static implicit operator PlanningRiskLimit(double value) => new(value);
}
