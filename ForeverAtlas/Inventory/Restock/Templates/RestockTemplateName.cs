using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Inventory.Restock.Templates;

public record RestockTemplateName(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator RestockTemplateName?(string? value) => value is null ? null : new(value);
}
