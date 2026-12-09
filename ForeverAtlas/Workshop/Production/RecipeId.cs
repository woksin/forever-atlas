namespace ForeverAtlas.Workshop.Production;

/// <summary>Identifies the profession recipe to plan production for.</summary>
public record RecipeId(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator RecipeId(int value) => new(value);
}
