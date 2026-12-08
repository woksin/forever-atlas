using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Agenda.Reminders;

public record ReminderText(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator ReminderText?(string? value) => value is { } present ? new(present) : null;
}
