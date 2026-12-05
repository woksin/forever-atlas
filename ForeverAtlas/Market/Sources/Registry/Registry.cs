using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Sources.Registry;

/// <summary>
/// One row of the source policy matrix: what a source is, what it may be used for and whether it is enabled.
/// Health and freshness are read separately, per market, from the source health view.
/// </summary>
[ReadModel]
public record MarketSource(
    ProviderId Id,
    string Name,
    string Origin,
    string FactType,
    string SchemaVersion,
    bool IsFixture,
    bool HasAdapter,
    bool Enabled,
    string TermsStatus,
    string? TermsReviewedOn,
    string Authorization,
    string RateLimit,
    string UpdateInterval,
    string Retention,
    string Attribution,
    string Remediation,
    string Limitations,
    IEnumerable<MarketSourceCapability> Capabilities)
{
    public static IEnumerable<MarketSource> RegisteredSources(MarketProviderRegistry registry) =>
        registry.Descriptors.Select(source => new MarketSource(
            source.Id,
            source.Name,
            source.Origin,
            source.FactType,
            source.SchemaVersion,
            source.IsFixture,
            source.HasAdapter,
            source.Policy.Enabled,
            source.Policy.TermsStatus,
            source.Policy.TermsReviewedOn?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            source.Policy.Authorization,
            source.Policy.RateLimit,
            source.Policy.UpdateInterval,
            source.Policy.Retention,
            source.Policy.Attribution,
            source.Policy.Remediation,
            source.Limitations,
            SourceRights.MatrixFor(source).Select(capability => new MarketSourceCapability(capability.Name, capability.Implemented, capability.Description)
            {
                Status = capability.Status
            })));
}

public record MarketSourceCapability(string Name, bool Implemented, string Description)
{
    public string Status { get; init; } = string.Empty;
}
