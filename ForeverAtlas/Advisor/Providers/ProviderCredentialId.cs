namespace ForeverAtlas.Advisor.Providers;

public record ProviderCredentialId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly ProviderCredentialId NotSet = new(Guid.Empty);
}
