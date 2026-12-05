namespace ForeverAtlas.Collections.Goals;

public record CollectibleId(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator CollectibleId(int value) => new(value);
}
