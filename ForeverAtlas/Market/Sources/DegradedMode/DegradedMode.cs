using System.Reactive.Linq;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.Health;
using ForeverAtlas.Market.Sources.Refreshing;

namespace ForeverAtlas.Market.Sources.DegradedMode;

/// <summary>The online feeds and their last known evidence, derived from the same health used by the retry worker.</summary>
[ReadModel]
public record DegradedSource(ProviderId Id, string Name, bool IsUnavailable, DateTimeOffset? NextRetryAt,
    DateTimeOffset? ManualRetryAt, IEnumerable<FeedEvidence> Feeds)
{
    public static ISubject<IEnumerable<DegradedSource>> DegradedSources(IReadModels models, MarketProviderRegistry registry) =>
        models.Observe<SourceHealth>(row => !row.IsFixture).Select(health => Describe(health, registry)).AsLiveQuery();

    static IEnumerable<DegradedSource> Describe(IEnumerable<SourceHealth> health, MarketProviderRegistry registry)
    {
        var rows = health.ToArray();
        var outages = new SourceOutages(rows);
        return registry.Descriptors.Where(source => source.Policy.Enabled && !source.IsFixture &&
                source.Capabilities.Any(capability => capability.Name == SourceCapabilities.MarketSnapshots && capability.Implemented))
            .Select(source => For(source, rows, outages)).ToArray();
    }

    static DegradedSource For(SourceDescriptor source, SourceHealth[] health, SourceOutages outages)
    {
        var unavailable = outages.Failures.Any(row => row.ProviderId == source.Id);
        var feeds = health.Where(row => row.ProviderId == source.Id && row.MarketKey != MarketKey.NotSet)
            .OrderBy(row => row.MarketKey.Value, StringComparer.Ordinal)
            .Select(row => new FeedEvidence(row.MarketKey, row.LastDataAt, outages.Affects(row.MarketKey, row.ProviderId)));
        var retry = RefreshRetry.For(source, health);
        return new(source.Id, source.Name, unavailable, retry?.NextRetryAt, retry?.ManualRetryAt, feeds.ToArray());
    }
}

public record FeedEvidence(MarketKey MarketKey, DateTimeOffset? LastDataAt, bool IsUnavailable);
