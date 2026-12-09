using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Inventory.MailRouting;

public record MailRoutingRuleName(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator MailRoutingRuleName?(string? value) => value is null ? null : new(value);
}
