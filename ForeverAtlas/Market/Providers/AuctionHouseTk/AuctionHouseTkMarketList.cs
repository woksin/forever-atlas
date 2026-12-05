using System.Text.Json;

namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

internal static class AuctionHouseTkMarketList
{
    const int MaxMarkets = 256;

    internal static ProviderResult<IReadOnlyList<DiscoveredMarket>> Read(JsonElement root, string[] configuredMarkets)
    {
        var list = ReadList(root);
        if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > MaxMarkets) return Invalid();
        var discovered = new List<DiscoveredMarket>();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var scopes = new HashSet<MarketKey>();
        foreach (var row in list.EnumerateArray())
        {
            if (ReadMarket(row) is not { } market || !keys.Add(market.ProviderMarketKey)) return Invalid();
            if (!configuredMarkets.Contains(market.ProviderMarketKey, StringComparer.OrdinalIgnoreCase)) continue;
            if (!scopes.Add(market.Scope.Key)) return Invalid();
            discovered.Add(market);
        }

        return discovered.Count == 0
            ? ProviderResult<IReadOnlyList<DiscoveredMarket>>.Failure(FailureClasses.NoData, "No configured market was found in the provider's market list.")
            : ProviderResult<IReadOnlyList<DiscoveredMarket>>.Success(discovered);
    }

    internal static bool IsMarketKey(string key) => IsText(key) && key is not ("." or "..") && !key.Contains('/') && !key.Contains('\\');

    internal static bool IsText(string? value) => value is { Length: <= 180 } &&
        !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);

    static JsonElement ReadList(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("markets", out var markets) ? markets : root;

    static DiscoveredMarket? ReadMarket(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object || ReadText(row, "key") is not { } key || !IsMarketKey(key)) return null;
        // The grouping field, not a number inside the market key, identifies the ruleset.
        var ruleset = ReadText(row, "grp");
        var region = ReadText(row, "region");
        var house = ReadText(row, "house");
        var faction = ReadText(row, "faction");
        var name = ReadText(row, "name");
        return ruleset is not null && region is not null && (house ?? faction) is { } scope
            ? new(key, new(region, ruleset, scope), name ?? key)
            : null;
    }

    static string? ReadText(JsonElement row, string property)
    {
        if (!row.TryGetProperty(property, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number when value.TryGetInt64(out _) => value.GetRawText(),
            _ => null
        };
        return IsText(text) ? text : throw new InvalidDataException("The provider returned an invalid market list.");
    }

    static ProviderResult<IReadOnlyList<DiscoveredMarket>> Invalid() =>
        ProviderResult<IReadOnlyList<DiscoveredMarket>>.Failure(FailureClasses.SchemaChanged, "The provider returned an invalid market list.");
}
