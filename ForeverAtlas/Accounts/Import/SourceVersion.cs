namespace ForeverAtlas.Accounts.Import;

public record SourceVersion(string Value) : ConceptAs<string>(Value)
{
    public static readonly SourceVersion Unknown = new("Unknown");

    public static implicit operator SourceVersion(string value) => new(value);
}
