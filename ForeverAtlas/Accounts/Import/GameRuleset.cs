namespace ForeverAtlas.Accounts.Import;

public record GameRuleset(string Value) : ConceptAs<string>(Value)
{
    public static readonly GameRuleset Unknown = new("Unknown");

    public static implicit operator GameRuleset(string value) => new(value);
}
