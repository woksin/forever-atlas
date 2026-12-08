namespace ForeverAtlas.Today.Preferences.Setting;

public record PlanningMinutes(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator PlanningMinutes(int value) => new(value);
}
