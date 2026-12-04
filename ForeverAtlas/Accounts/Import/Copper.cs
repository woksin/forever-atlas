namespace ForeverAtlas.Accounts.Import;

public record Copper(long Value) : ConceptAs<long>(Value)
{
    public static implicit operator Copper(long value) => new(value);
}
