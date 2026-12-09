using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>
/// Treats provider output as untrusted: rows with implausible identifiers, prices, quantities or times are dropped and counted.
/// A dropped value is never replaced by a default.
/// </summary>
public static class MarketBatchValidation
{
    // An ask above this is a malformed row, not a price (ten million gold).
    const long MaxPlausibleCopper = 100_000_000_000;

    // A provider clock may run slightly ahead; anything further in the future is rejected.
    static readonly TimeSpan _clockSkew = TimeSpan.FromMinutes(10);

    public static ValidatedBatch Validate(MarketBatch batch, DateTimeOffset now)
    {
        var rejected = batch.RejectedProviderRows;
        var items = new List<ItemSnapshots>(batch.Items.Count);
        foreach (var item in batch.Items)
        {
            if (item.ItemId <= 0)
            {
                rejected += Math.Max(1, item.Snapshots.Count);
                continue;
            }

            var snapshots = item.Snapshots.Where(snapshot => IsPlausible(snapshot, now)).ToArray();
            rejected += item.Snapshots.Count - snapshots.Length;
            if (snapshots.Length > 0)
            {
                items.Add(item with { Name = string.IsNullOrWhiteSpace(item.Name) ? $"Item {item.ItemId}" : item.Name.Trim(), Snapshots = snapshots });
            }
        }

        return new(batch with { Items = items }, rejected);
    }

    static bool IsPlausible(ObservedSnapshot snapshot, DateTimeOffset now) =>
        snapshot.ObservedAt <= now + _clockSkew
        && snapshot.ObservedAt > DateTimeOffset.UnixEpoch
        && IsPrice(snapshot.MinAskCopper)
        && IsPrice(snapshot.MedianAskCopper)
        && snapshot.Listings is null or >= 0
        && snapshot.Quantity is null or >= 0
        && (snapshot.MinimumAskStackQuantity is null || snapshot.MinimumAskStackQuantity > 0 && snapshot.MinAskCopper > 0)
        && (snapshot.Depth is null || snapshot.Depth.All(level => level.UnitPriceCopper is > 0 and <= MaxPlausibleCopper && level.Quantity > 0 && level.Listings >= 0));

    static bool IsPrice(long? copper) => copper is null or (> 0 and <= MaxPlausibleCopper);
}

public record ValidatedBatch(MarketBatch Batch, int RejectedRows);
