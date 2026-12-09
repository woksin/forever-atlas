using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.WeekPlan;

public record WeekBlockSourceId(Guid Value) : ConceptAs<Guid>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WeekBlockSourceId?(Guid? value) => value is { } id ? new(id) : null;
}
