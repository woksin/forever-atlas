namespace ForeverAtlas.Accounts.Import;

public record GameBuild(string Value) : ConceptAs<string>(Value)
{
    public static readonly GameBuild Unknown = new("Unknown");

    public static implicit operator GameBuild(string value) => new(value);
}
