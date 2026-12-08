using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Goals.Tree;

public record AccountGoalName(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator AccountGoalName?(string? value) => value is null ? null : new(value);
}
