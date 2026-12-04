namespace ForeverAtlas.Accounts.Import;

public record BatchKey(string Value) : ConceptAs<string>(Value)
{
    public static readonly BatchKey Unknown = new("Unknown");

    public static implicit operator BatchKey(string value) => new(value);
}
