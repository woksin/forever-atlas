using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

/// <summary>
/// Adapter skeleton for the documented AuctionHouse.tk.gg API (spec §9.2). Disabled by default.
/// The response shapes it reads were taken from the product specification's description, not verified against the live API:
/// treat every field name here as an assumption until a recorded, permitted sample confirms it.
/// </summary>
public class AuctionHouseTkProvider(HttpClient http, IOptions<AuctionHouseTkOptions> options) : IMarketDiscovery, IMarketSnapshots
{
    public const string Id = "auctionhouse-tk";
    public const string SchemaVersion = "unverified-0";

    // An ask above this is treated as a malformed row, not a price.
    const long MaxPlausibleCopper = 100_000_000_000;

    readonly AuctionHouseTkOptions _options = options.Value;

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
        "Disabled until the terms are reviewed. Field names are assumptions. No retry, conditional request or rate limiter yet.");

    public async Task<ProviderResult<IReadOnlyList<DiscoveredMarket>>> DiscoverMarkets(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!_options.IsPermitted)
        {
            return ProviderResult<IReadOnlyList<DiscoveredMarket>>.Failure(FailureClasses.Disabled, "The adapter is disabled until its terms are reviewed.");
        }

        var response = await Get("/api/markets", cancellationToken);
        if (!response.IsSuccess)
        {
            return ProviderResult<IReadOnlyList<DiscoveredMarket>>.Failure(response.FailureClass!, response.Reason!);
        }

        using var document = response.Value!;
        var markets = Elements(document.RootElement, "markets")
            .Select(ToMarket)
            .OfType<DiscoveredMarket>()
            .Where(market => _options.Markets.Contains(market.ProviderMarketKey, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        return markets.Length == 0
            ? ProviderResult<IReadOnlyList<DiscoveredMarket>>.Failure(FailureClasses.NoData, "No configured market was found in the provider's market list.")
            : ProviderResult<IReadOnlyList<DiscoveredMarket>>.Success(markets);
    }

    public async Task<ProviderResult<MarketBatch>> FetchSnapshots(DiscoveredMarket market, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!_options.IsPermitted)
        {
            return ProviderResult<MarketBatch>.Failure(FailureClasses.Disabled, "The adapter is disabled until its terms are reviewed.");
        }

        var response = await Get($"/api/m/{Uri.EscapeDataString(market.ProviderMarketKey)}", cancellationToken);
        if (!response.IsSuccess)
        {
            return ProviderResult<MarketBatch>.Failure(response.FailureClass!, response.Reason!);
        }

        using var document = response.Value!;
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("f", out var fields) || fields.ValueKind != JsonValueKind.Array
            || ObservedAt(root) is not { } observedAt)
        {
            return ProviderResult<MarketBatch>.Failure(FailureClasses.SchemaChanged, "The screener response has no declared field list or no observation time.");
        }

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var index = 0;
        foreach (var field in fields.EnumerateArray())
        {
            if (field.ValueKind == JsonValueKind.String)
            {
                columns.TryAdd(field.GetString()!, index);
            }

            index++;
        }

        if (!columns.ContainsKey(_options.Columns.ItemId) || !columns.ContainsKey(_options.Columns.MinAsk))
        {
            return ProviderResult<MarketBatch>.Failure(FailureClasses.SchemaChanged, "The declared fields do not contain the item and ask columns.");
        }

        var items = Elements(root, "rows")
            .Where(row => row.ValueKind == JsonValueKind.Array)
            .Select(row => ToItem(row, columns, observedAt))
            .OfType<ItemSnapshots>()
            .ToArray();

        return ProviderResult<MarketBatch>.Success(new(market, now, SchemaVersion, items));
    }

    static IEnumerable<JsonElement> Elements(JsonElement root, string property)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root.EnumerateArray();
        }

        return root.ValueKind == JsonValueKind.Object && root.TryGetProperty(property, out var nested) && nested.ValueKind == JsonValueKind.Array
            ? nested.EnumerateArray()
            : Enumerable.Empty<JsonElement>();
    }

    static DiscoveredMarket? ToMarket(JsonElement element)
    {
        // The grouping field, not a number inside the market key, identifies the ruleset.
        if (element.ValueKind != JsonValueKind.Object
            || Text(element, "key") is not { } key
            || Text(element, "grp") is not { } ruleset
            || Text(element, "region") is not { } region
            || (Text(element, "house") ?? Text(element, "faction")) is not { } house)
        {
            return null;
        }

        return new(key, new(region, ruleset, house), Text(element, "name") ?? key);
    }

    static string? Text(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number)
        {
            return value.GetRawText();
        }

        return value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString() : null;
    }

    static DateTimeOffset? ObservedAt(JsonElement root)
    {
        if (!root.TryGetProperty("ts", out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var seconds))
        {
            return seconds > 0 && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
        }

        return value.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(value.GetString(), out var parsed)
            ? parsed.ToUniversalTime()
            : null;
    }

    ItemSnapshots? ToItem(JsonElement row, Dictionary<string, int> columns, DateTimeOffset observedAt)
    {
        var cells = row.EnumerateArray().ToArray();
        var itemId = Number(cells, columns, _options.Columns.ItemId);
        if (itemId is null or <= 0 or > int.MaxValue)
        {
            return null;
        }

        // A null cell stays null: a missing value is never read as zero.
        var snapshot = new ObservedSnapshot(
            observedAt,
            Price(Number(cells, columns, _options.Columns.MinAsk)),
            Price(Number(cells, columns, _options.Columns.MedianAsk)),
            Number(cells, columns, _options.Columns.Listings) is { } listings and >= 0 and <= int.MaxValue ? (int)listings : null,
            Number(cells, columns, _options.Columns.Quantity) is { } quantity and >= 0 ? quantity : null,
            Depth: null);

        var name = columns.TryGetValue(_options.Columns.Name, out var nameIndex) && nameIndex < cells.Length && cells[nameIndex].ValueKind == JsonValueKind.String
            ? cells[nameIndex].GetString()
            : null;
        return new((int)itemId.Value, name ?? $"Item {itemId}", ItemCategories.Other, [snapshot]);
    }

    static long? Price(long? copper) => copper is > 0 and <= MaxPlausibleCopper ? copper : null;

    static long? Number(JsonElement[] cells, Dictionary<string, int> columns, string column) =>
        columns.TryGetValue(column, out var index) && index < cells.Length && cells[index].ValueKind == JsonValueKind.Number && cells[index].TryGetInt64(out var value)
            ? value
            : null;

    async Task<ProviderResult<JsonDocument>> Get(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(new Uri(new Uri(_options.BaseUrl), path), cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return ProviderResult<JsonDocument>.Failure(Classify(response.StatusCode), $"The provider answered {(int)response.StatusCode}.");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return ProviderResult<JsonDocument>.Success(await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken));
        }
        catch (JsonException)
        {
            return ProviderResult<JsonDocument>.Failure(FailureClasses.SchemaChanged, "The provider's answer was not valid JSON.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            return ProviderResult<JsonDocument>.Failure(FailureClasses.Unavailable, "The provider could not be reached.");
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
