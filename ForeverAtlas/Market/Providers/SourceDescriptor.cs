namespace ForeverAtlas.Market.Providers;

/// <summary>
/// What a market source is, what it can do and under which reviewed policy it may be used (spec §9.3, §9.4).
/// </summary>
public record SourceDescriptor(
    ProviderId Id,
    string Name,
    string Origin,
    string FactType,
    string SchemaVersion,
    bool IsFixture,
    bool HasAdapter,
    IReadOnlyList<SourceCapability> Capabilities,
    SourcePolicy Policy,
    string Limitations);

/// <summary>
/// One capability of a source. A source is used only for the capabilities it declares.
/// </summary>
public record SourceCapability(string Name, bool Implemented, string Description)
{
    public string Status { get; init; } = Implemented ? SourceCapabilityStatuses.Supported : SourceCapabilityStatuses.Unavailable;
}

/// <summary>
/// The reviewed usage policy of a source. A source with unreviewed terms stays disabled for automatic ingestion.
/// </summary>
public record SourcePolicy(
    bool Enabled,
    string TermsStatus,
    DateOnly? TermsReviewedOn,
    string Authorization,
    string RateLimit,
    string UpdateInterval,
    string Retention,
    string Attribution,
    string Remediation);
