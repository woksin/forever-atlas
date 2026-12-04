namespace ForeverAtlas.Accounts.Import;

public record AccountAlias(string Value) : ConceptAs<string>(Value)
{
    public static readonly AccountAlias Unknown = new("Unknown");

    public static implicit operator AccountAlias(string value) => new(value);
}
