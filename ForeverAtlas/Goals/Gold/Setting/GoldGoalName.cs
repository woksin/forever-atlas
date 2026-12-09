using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Goals.Gold.Setting;

public record GoldGoalName(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator GoldGoalName?(string? value) => value is null ? null : new(value);
}
