using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.WeekPlan;

public record WeekBlockDay(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WeekBlockDay?(string? value) => value is null ? null : new(value);
}
