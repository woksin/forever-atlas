namespace ForeverAtlas.Accounts.Import;

public record SourceName(string Value) : ConceptAs<string>(Value)
{
    public static readonly SourceName Unknown = new("Unknown");

    public static implicit operator SourceName(string value) => new(value);
}
