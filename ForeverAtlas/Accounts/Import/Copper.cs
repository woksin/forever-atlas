namespace ForeverAtlas.Accounts.Import;

public record Copper(long Value) : ConceptAs<long>(Value)
{
    public static implicit operator Copper(long value) => new(value);

    public static implicit operator Copper?(long? value) => value.HasValue ? new Copper(value.Value) : null;
}
