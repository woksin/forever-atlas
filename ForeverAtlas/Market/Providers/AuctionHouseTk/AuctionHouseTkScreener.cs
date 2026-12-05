using System.Text.Json;

namespace ForeverAtlas.Market.Providers.AuctionHouseTk;

internal static class AuctionHouseTkScreener
{
    const int MaxColumns = 64;
    const int MaxRows = 25_000;
    const long MaxPlausibleCopper = 100_000_000_000;
    const long MaxMarketCount = 10_000_000;
    static readonly TimeSpan _maxAge = TimeSpan.FromHours(48);
    static readonly TimeSpan _clockSkew = TimeSpan.FromMinutes(10);

    internal static ProviderResult<MarketBatch> Read(JsonElement root, AuctionHouseTkColumns mapping, DiscoveredMarket market, DateTimeOffset retrievedAt)
    {
        if (!TryReadHeader(root, out var fields, out var observedAt))
            return Invalid("The screener response has no declared field list or no observation time.");

        var age = retrievedAt - observedAt;
        if (age < -_clockSkew || age > _maxAge)
            return Invalid("The screener response has an implausible observation time.");
        if (observedAt > retrievedAt) observedAt = retrievedAt;

        var columns = ReadColumns(fields);
        if (columns is null) return Invalid("The screener response has an invalid field list.");
        if (!columns.ContainsKey(mapping.ItemId) || !columns.ContainsKey(mapping.MinAsk))
            return Invalid("The declared fields do not contain the item and ask columns.");
        if (!root.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() > MaxRows)
            return Invalid("The screener response has an invalid row list.");

        return ReadRows(rows, new ScreenerColumns(columns, mapping), market, new BatchTimes(observedAt, retrievedAt));
    }

    static bool TryReadHeader(JsonElement root, out JsonElement fields, out DateTimeOffset observedAt)
    {
        fields = default;
        observedAt = default;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("f", out fields) || fields.ValueKind != JsonValueKind.Array)
            return false;
        if (ReadObservedAt(root) is not { } timestamp) return false;
        observedAt = timestamp;
        return true;
    }

    static ProviderResult<MarketBatch> ReadRows(JsonElement rows, ScreenerColumns columns, DiscoveredMarket market, BatchTimes times)
    {
        var items = new List<ItemSnapshots>();
        var ids = new HashSet<int>();
        var rejectedRows = 0;
        foreach (var element in rows.EnumerateArray())
        {
            if (columns.Read(element) is not { } row) return Invalid("The screener response has a malformed row.");
            if (!row.IsPlausible)
            {
                rejectedRows++;
                continue;
            }
            var item = row.ToItem(times.ObservedAt);
            if (!ids.Add(item.ItemId)) return Invalid("The screener response contains duplicate item rows.");
            items.Add(item);
        }

        return items.Count == 0 && rejectedRows > 0
            ? Invalid("The screener response had no plausible rows.")
            : ProviderResult<MarketBatch>.Success(new MarketBatch(market, times.RetrievedAt, AuctionHouseTkProvider.SchemaVersion, items)
            {
                RejectedProviderRows = rejectedRows
            });
    }

    static Dictionary<string, int>? ReadColumns(JsonElement fields)
    {
        if (fields.GetArrayLength() > MaxColumns) return null;
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields.EnumerateArray())
        {
            if (field.ValueKind != JsonValueKind.String || field.GetString() is not { } name ||
                !AuctionHouseTkMarketList.IsText(name) || !columns.TryAdd(name, columns.Count)) return null;
        }
        return columns;
    }

    static DateTimeOffset? ReadObservedAt(JsonElement root)
    {
        if (!root.TryGetProperty("ts", out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt64(out var seconds) => FromUnixTime(seconds),
            JsonValueKind.String when HasTimeZone(value.GetString()) && value.TryGetDateTimeOffset(out var parsed) => parsed.ToUniversalTime(),
            _ => null
        };
    }

    static DateTimeOffset? FromUnixTime(long seconds) => seconds > 0 && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds()
        ? DateTimeOffset.FromUnixTimeSeconds(seconds)
        : null;

    // Zone-less timestamps would change meaning with the host's time zone.
    static bool HasTimeZone(string? text) => text is { Length: > 6 } && (text.EndsWith('Z') || text[^6] is '+' or '-');

    static ProviderResult<MarketBatch> Invalid(string reason) => ProviderResult<MarketBatch>.Failure(FailureClasses.SchemaChanged, reason);

    readonly record struct BatchTimes(DateTimeOffset ObservedAt, DateTimeOffset RetrievedAt);

    sealed class ScreenerColumns(Dictionary<string, int> columns, AuctionHouseTkColumns mapping)
    {
        readonly int _id = columns[mapping.ItemId];
        readonly int _minimum = columns[mapping.MinAsk];
        readonly int _median = columns.GetValueOrDefault(mapping.MedianAsk, -1);
        readonly int _listings = columns.GetValueOrDefault(mapping.Listings, -1);
        readonly int _quantity = columns.GetValueOrDefault(mapping.Quantity, -1);
        readonly int _name = columns.GetValueOrDefault(mapping.Name, -1);

        internal ScreenerRow? Read(JsonElement row)
        {
            if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != columns.Count ||
                !ReadNumber(row, _id, out var id) || id is null || !ReadPrice(row, _minimum, out var minimum) ||
                !ReadPrice(row, _median, out var median) || !ReadNumber(row, _listings, out var listings) ||
                !ReadNumber(row, _quantity, out var quantity)) return null;
            var cell = CellAt(row, _name);
            if (cell.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                return new(id.Value, minimum, median, listings, quantity, null);
            return cell.ValueKind == JsonValueKind.String && AuctionHouseTkMarketList.IsText(cell.GetString())
                ? new(id.Value, minimum, median, listings, quantity, cell.GetString())
                : null;
        }

        static JsonElement CellAt(JsonElement row, int index) => index < 0 ? default : row[index];

        static bool ReadNumber(JsonElement row, int index, out long? number)
        {
            number = null;
            var cell = CellAt(row, index);
            if (cell.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return true;
            if (cell.ValueKind != JsonValueKind.Number || !cell.TryGetInt64(out var value)) return false;
            number = value;
            return true;
        }

        static bool ReadPrice(JsonElement row, int index, out decimal? price)
        {
            price = null;
            var cell = CellAt(row, index);
            if (cell.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return true;
            if (cell.ValueKind != JsonValueKind.Number || !cell.TryGetDecimal(out var value)) return false;
            price = value;
            return true;
        }
    }

    sealed record ScreenerRow(long Id, decimal? Minimum, decimal? Median, long? Listings, long? Quantity, string? Name)
    {
        internal bool IsPlausible => Id is > 0 and <= int.MaxValue && IsPrice(Minimum) && IsPrice(Median) &&
            !(Minimum > Median) && IsCount(Listings) && IsCount(Quantity) &&
            (Listings != 0 || (Minimum is null && Median is null && Quantity is null or 0));

        internal ItemSnapshots ToItem(DateTimeOffset observedAt) => new((int)Id, Name ?? $"Item {Id}", ItemCategories.Other,
            [new(observedAt, ToCopper(Minimum), ToCopper(Median), (int?)Listings, Quantity, Depth: null)]);

        static bool IsPrice(decimal? price) => price is null or (>= 1 and <= MaxPlausibleCopper);

        static long? ToCopper(decimal? price) => price is { } value ? (long)Math.Round(value, MidpointRounding.ToEven) : null;

        static bool IsCount(long? count) => count is null or (>= 0 and <= MaxMarketCount);
    }
}
