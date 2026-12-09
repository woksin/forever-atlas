namespace ForeverAtlas.Progression.Raids;

/// <summary>The recorded display name of the content selected for a raid plan.</summary>
public record RaidContentName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator RaidContentName(string value) => new(value);
}
