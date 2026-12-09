using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.ItemTimeline.Reviewing;

/// <summary>Recent dated section samples on one character stream, preserving their original import identity.</summary>
[ReadModel]
public record InventoryCountHistory(CharacterId Id, WorkspaceId WorkspaceId, bool IsDemo, ImportBatchId BatchId,
    CharacterId Origin, InventoryCountSeries[] Series)
{
    const int SeriesPerLocation = 4;

    public static InventoryCountHistory Reduce(CharacterObserved observed, InventoryCountHistory? current, EventContext context)
    {
        var origin = CharacterId.For(observed.WorkspaceId, observed.AccountAlias, observed.SourceCharacterKey);
        return current is null
            ? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.IsDemo, observed.ImportBatchId, origin, [])
            : current with { BatchId = observed.ImportBatchId, Origin = origin };
    }

    public static InventoryCountHistory? Reduce(WorkspaceItemRemoved removed, InventoryCountHistory? current) => null;
    public static InventoryCountHistory? Reduce(CharacterRemovedWithWorkspace removed, InventoryCountHistory? current) => null;

    public static InventoryCountHistory? Reduce(InventorySectionObserved observed, InventoryCountHistory? current) =>
        current?.Observe(observed.ImportBatchId, observed.Container switch
        {
            InventoryContainer.Bags => ItemTimelineLocation.Bags,
            InventoryContainer.Bank => ItemTimelineLocation.Bank,
            InventoryContainer.Mail => ItemTimelineLocation.Mail,
            _ => throw new ArgumentOutOfRangeException(nameof(observed))
        }, observed.Source, observed.ObservedAt, observed.Completeness,
            observed.Items.Select(item => (item.ItemId, item.Quantity)));

    public static InventoryCountHistory? Reduce(AuctionListingsObserved observed, InventoryCountHistory? current) =>
        current?.Observe(observed.ImportBatchId, ItemTimelineLocation.Auctions, observed.Source, observed.ObservedAt,
            observed.Completeness, observed.Listings.Select(listing => (listing.ItemId, listing.Quantity)));

    InventoryCountHistory Observe(ImportBatchId batchId, ItemTimelineLocation location, string? source, DateTimeOffset? observedAt,
        SectionCompleteness completeness, IEnumerable<(int ItemId, int Quantity)> items)
    {
        if (BatchId != batchId || observedAt is not { } at) return this;
        if (string.IsNullOrWhiteSpace(source) || source == SourceName.Unknown.Value) return this;

        var prior = Series.SingleOrDefault(series => series.Location == location && series.Origin == Origin && series.Source == source);
        var series = prior ?? new(Origin, location, source, []);
        if (series.Samples.Length == InventoryCountSeries.SampleLimit && at < series.Samples[^1].At) return this;

        InventoryItemCount[] counts = completeness == SectionCompleteness.Unknown ? [] : InventoryItemCounts.Positive(items)
            .OrderBy(pair => pair.Key).Select(pair => new InventoryItemCount(pair.Key, pair.Value)).ToArray();
        var sample = new InventoryCountSample(at, completeness, counts);
        var samples = InventoryCountSeries.Recent(series.Samples.Append(sample));
        return samples.SequenceEqual(series.Samples) ? this : Retain(prior, series with { Samples = samples });
    }

    InventoryCountHistory Retain(InventoryCountSeries? prior, InventoryCountSeries next)
    {
        var retained = Series.Where(entry => entry.Location == next.Location && entry != prior)
            .Append(next).OrderByDescending(entry => entry.Samples[0].At)
            .ThenBy(entry => entry.Source, StringComparer.Ordinal).ThenBy(entry => entry.Origin.Value).Take(SeriesPerLocation);
        return this with { Series = [.. Series.Where(entry => entry.Location != next.Location), .. retained] };
    }
}

public record InventoryCountSeries(CharacterId Origin, ItemTimelineLocation Location, string Source, InventoryCountSample[] Samples)
{
    internal const int SampleLimit = 16;

    internal static InventoryCountSample[] Recent(IEnumerable<InventoryCountSample> samples) =>
        [.. samples.GroupBy(sample => sample.At).OrderByDescending(group => group.Key).Take(SampleLimit).Select(Resolve)];

    static InventoryCountSample Resolve(IEnumerable<InventoryCountSample> atSameTime)
    {
        // A cached repeat is not a new observation. A more complete read wins at the same time;
        // conflicting reads of the same completeness cannot establish a count.
        var best = atSameTime.MaxBy(sample => sample.Completeness)!;
        return !best.Conflicting && atSameTime.Any(sample => Disagrees(best, sample))
            ? best with { Counts = [], Conflicting = true }
            : best;
    }

    static bool Disagrees(InventoryCountSample best, InventoryCountSample other) =>
        best.Completeness == other.Completeness && (other.Conflicting || !best.Counts.SequenceEqual(other.Counts));
}

public record InventoryCountSample(DateTimeOffset At, SectionCompleteness Completeness, InventoryItemCount[] Counts, bool Conflicting = false);

public record InventoryItemCount(int ItemId, long Quantity);
