using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.WeekPlan.Placing;

public record WeekBlockTitle(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WeekBlockTitle?(string? value) => value is null ? null : new(value);
}
