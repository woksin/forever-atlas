namespace ForeverAtlas.Accounts.Import;

public record GameRegion(string Value) : ConceptAs<string>(Value)
{
    public static readonly GameRegion Unknown = new("Unknown");

    public static implicit operator GameRegion(string value) => new(value);
}
