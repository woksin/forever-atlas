namespace ForeverAtlas.Advisor.Providers;

public record ProviderModel(string Value) : ConceptAs<string>(Value)
{
    public static readonly ProviderModel NotSet = new(string.Empty);
}
