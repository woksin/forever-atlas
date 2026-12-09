using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

public record WeekBlockKind(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WeekBlockKind?(string? value) => value is { } present ? new(present) : null;
}
