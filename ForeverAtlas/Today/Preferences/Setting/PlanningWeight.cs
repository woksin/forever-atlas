namespace ForeverAtlas.Today.Preferences.Setting;

public record PlanningWeight(double Value) : ConceptAs<double>(Value)
{
    public static implicit operator PlanningWeight(double value) => new(value);
}
