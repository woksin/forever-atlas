namespace ForeverAtlas.Progression.Catalog;

public record ItemKey(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator ItemKey(int value) => new(value);
}

public record QuestKey(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator QuestKey(int value) => new(value);
}

public record FactionKey(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator FactionKey(int value) => new(value);
}

public record ContentKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator ContentKey(string value) => new(value);
}

public record AttunementKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator AttunementKey(string value) => new(value);
}

public record StatKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator StatKey(string value) => new(value);
}
