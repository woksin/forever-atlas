namespace ForeverAtlas.Market;

public record ProviderId(string Value) : ConceptAs<string>(Value)
{
    public static readonly ProviderId NotSet = new(string.Empty);

    public static implicit operator ProviderId(string value) => new(value);
}
