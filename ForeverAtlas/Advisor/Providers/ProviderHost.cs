namespace ForeverAtlas.Advisor.Providers;

public record ProviderHost(string Value) : ConceptAs<string>(Value)
{
    public static readonly ProviderHost NotSet = new(string.Empty);
}
