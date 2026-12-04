namespace ForeverAtlas.Accounts.Import;

public record CharacterName(string Value) : ConceptAs<string>(Value)
{
    public static readonly CharacterName Unknown = new("Unknown");

    public static implicit operator CharacterName(string value) => new(value);
}
