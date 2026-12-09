using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Today.Actions;

/// <summary>The stable key of a suggested activity, independent of its current occurrence.</summary>
public record ActivityKey(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator ActivityKey?(string? value) => value is null ? null : new(value);
}
