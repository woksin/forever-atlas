namespace ForeverAtlas.Collections.Catalog;

/// <summary>The catalog display name of a collectible.</summary>
public record CollectibleName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator CollectibleName(string value) => new(value);
}
