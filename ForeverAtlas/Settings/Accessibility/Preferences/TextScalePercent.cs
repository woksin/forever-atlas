namespace ForeverAtlas.Settings.Accessibility.Preferences;

public record TextScalePercent(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator TextScalePercent(int value) => new(value);
}
