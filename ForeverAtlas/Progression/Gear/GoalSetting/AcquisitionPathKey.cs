using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Progression.Gear.GoalSetting;

public record AcquisitionPathKey(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator AcquisitionPathKey?(string? value) => value is null ? null : new(value);
}
