using System.Net;
using System.Text.Json;
using ForeverAtlas.Infrastructure.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

/// <summary>
/// Adapter skeleton for the documented AuctionHouse.tk.gg API (spec §9.2). Disabled by default.
/// The response shapes it reads were taken from the product specification's description, not verified against the live API:
/// treat every field name here as an assumption until a recorded, permitted sample confirms it.
/// </summary>
[method: ActivatorUtilitiesConstructor]
public class AuctionHouseTkProvider(HttpClient http, IOptions<AuctionHouseTkOptions> options, TimeProvider clock) : IMarketDiscovery, IMarketSnapshots
{
    public const string Id = "auctionhouse-tk";
    public const string SchemaVersion = "unverified-0";

    const int MaxResponseBytes = 8 * 1024 * 1024;
    const int MaxJsonDepth = 16;
    static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    readonly AuctionHouseTkOptions _options = options.Value;

    public AuctionHouseTkProvider(HttpClient http, IOptions<AuctionHouseTkOptions> options)
        : this(http, options, TimeProvider.System)
    {
    }

    public SourceDescriptor Descriptor => new(
        Id,
        "AuctionHouse.tk.gg",
        _options.BaseUrl,
        FactTypes.Community,
        SchemaVersion,
        IsFixture: false,
        HasAdapter: true,
        [
            new(SourceCapabilities.MarketDiscovery, true, "Reads the provider's market list; ruleset grouping comes from the provider's grouping field."),
            new(SourceCapabilities.MarketSnapshots, true, "One house screener per configured market. Unverified row schema."),
            new(SourceCapabilities.PriceHistory, false, "Per-item history on demand. Not implemented."),
            new(SourceCapabilities.RecipeCatalog, false, "Recipe list. Not implemented.")
        ],
        new(
            _options.IsPermitted,
            _options.TermsReviewedOn is null ? TermsStatuses.Unreviewed : TermsStatuses.Reviewed,
            _options.TermsReviewedOn,
            "None documented in the specification; unverified.",
            "At most one screener request per market per hour.",
            "Hourly, per the specification; unverified.",
            "Not decided. Do not retain long term before a rights review.",
            "AuctionHouse.tk.gg",
            "Read the provider's terms, record the review date in configuration, verify the row schema against a permitted sample, then enable."),
        "Disabled until the terms are reviewed. Field names are assumptions. Transient failures retry with backoff. No conditional requests.");

    public Task<ProviderResult<IReadOnlyList<DiscoveredMarket>>> DiscoverMarkets(DateTimeOffset now, CancellationToken cancellationToken) =>
        Get("/api/markets", root => AuctionHouseTkMarketList.Read(root, _options.Markets), cancellationToken);

    public Task<ProviderResult<MarketBatch>> FetchSnapshots(DiscoveredMarket market, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (_options.IsPermitted && !IsConfigured(market.ProviderMarketKey))
        {
            return Task.FromResult(ProviderResult<MarketBatch>.Failure(FailureClasses.NoData, "The market is not configured for this provider."));
        }

        return Get($"/api/m/{Uri.EscapeDataString(market.ProviderMarketKey)}",
            root => AuctionHouseTkScreener.Read(root, _options.Columns, market, clock.GetUtcNow()), cancellationToken);
    }

    bool IsConfigured(string key) =>
        AuctionHouseTkMarketList.IsMarketKey(key) && _options.Markets.Contains(key, StringComparer.OrdinalIgnoreCase);

    async Task<ProviderResult<T>> Get<T>(string path, Func<JsonElement, ProviderResult<T>> parse, CancellationToken cancellationToken)
    {
        if (!_options.IsPermitted)
            return ProviderResult<T>.Failure(FailureClasses.Disabled, "The adapter is disabled until its terms are reviewed.");

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_timeout);
        try
        {
            using var response = await http.GetAsync(new Uri(new Uri(_options.BaseUrl), path), HttpCompletionOption.ResponseHeadersRead, deadline.Token);
            if (!response.IsSuccessStatusCode)
            {
                return ProviderResult<T>.Failure(Classify(response.StatusCode), $"The provider answered {(int)response.StatusCode}.");
            }

            using var document = await BoundedHttpResponse.ReadJson(response.Content, MaxResponseBytes, MaxJsonDepth, deadline.Token);
            return Parse(document.RootElement, parse);
        }
        catch (JsonException)
        {
            return ProviderResult<T>.Failure(FailureClasses.SchemaChanged, "The provider's answer was not valid JSON.");
        }
        catch (InvalidDataException exception)
        {
            return ProviderResult<T>.Failure(FailureClasses.SchemaChanged, exception.Message);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException or UriFormatException)
        {
            return ProviderResult<T>.Failure(FailureClasses.Unavailable, "The provider could not be reached.");
        }
    }

    static ProviderResult<T> Parse<T>(JsonElement root, Func<JsonElement, ProviderResult<T>> parse)
    {
        try
        {
            return parse(root);
        }
        catch (InvalidOperationException)
        {
            // JsonDocument can defer decoding string properties and values until they are accessed.
            return ProviderResult<T>.Failure(FailureClasses.SchemaChanged, "The provider's answer was not valid JSON.");
        }
    }

    static string Classify(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => FailureClasses.Unauthorized,
        HttpStatusCode.NotFound or HttpStatusCode.Gone => FailureClasses.NotSupported,
        HttpStatusCode.TooManyRequests => FailureClasses.RateLimited,
        _ => FailureClasses.Unavailable
    };
}
