namespace ForeverAtlas.Content;

/// <summary>
/// Stable identifier of something a content fact is about (item, recipe, profession, activity or content key).
/// </summary>
public record SubjectKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator SubjectKey(string value) => new(value);
}
