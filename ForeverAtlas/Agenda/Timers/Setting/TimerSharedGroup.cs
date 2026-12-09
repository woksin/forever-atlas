using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.Timers.Setting;

public record TimerSharedGroup(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator TimerSharedGroup?(string? value) => value is null ? null : new(value);
}
