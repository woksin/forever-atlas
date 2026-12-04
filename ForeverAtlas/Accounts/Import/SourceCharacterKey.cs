namespace ForeverAtlas.Accounts.Import;

public record SourceCharacterKey(string Value) : ConceptAs<string>(Value)
{
    public static readonly SourceCharacterKey Unknown = new("Unknown");

    public static implicit operator SourceCharacterKey(string value) => new(value);
}
