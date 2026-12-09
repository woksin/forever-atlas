using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Today.Actions.Completing;

/// <summary>Identifies which instance of an activity was completed.</summary>
public record ActivityOccurrenceKey(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator ActivityOccurrenceKey?(string? value) => value is null ? null : new(value);
}
