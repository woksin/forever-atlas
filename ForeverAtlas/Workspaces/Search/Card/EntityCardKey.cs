namespace ForeverAtlas.Workspaces.Search.Card;

public record EntityCardKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator EntityCardKey(string value) => new(value);
}
