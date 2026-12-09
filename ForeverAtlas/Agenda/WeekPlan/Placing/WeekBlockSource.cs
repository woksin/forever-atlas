using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

public record WeekBlockSource(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WeekBlockSource?(string? value) => value is { } present ? new(present) : null;
}
