using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Restock.History;

/// <summary>Bounded observation history on the character stream. No rates or inferred transactions are stored.</summary>
[ReadModel]
public record RestockHistory
{
    const int MaximumStockSnapshots = 32;
    const int MaximumSightings = 64;

    public required CharacterId Id { get; init; }
    public required WorkspaceId WorkspaceId { get; init; }
    public RestockStockSnapshot[] Stock { get; init; } = [];
    public RestockMovementSighting[] Sightings { get; init; } = [];
    public RestockContainerObservation? PendingBags { get; init; }

    public static RestockHistory Reduce(CharacterObserved observed, RestockHistory? current, EventContext context) =>
        current is null ? new() { Id = new(Guid.Parse(context.EventSourceId.Value)), WorkspaceId = observed.WorkspaceId }
            : current with { PendingBags = null };

    public static RestockHistory? Reduce(WorkspaceItemRemoved removed, RestockHistory? current) => null;
    public static RestockHistory? Reduce(CharacterRemovedWithWorkspace removed, RestockHistory? current) => null;

    public static RestockHistory? Reduce(InventorySectionObserved observed, RestockHistory? current) => current?.Include(observed);

    public static RestockHistory? Reduce(AuctionListingsObserved observed, RestockHistory? current) =>
        observed.ObservedAt is { } at && observed.Completeness != SectionCompleteness.Unknown
            ? current?.WithSighting(at, observed.Listings.Select(listing => listing.ItemId))
            : current;

    RestockHistory Include(InventorySectionObserved observed)
    {
        if (observed.ObservedAt is not { } at || observed.Completeness == SectionCompleteness.Unknown) return this;
        return observed.Container switch
        {
            InventoryContainer.Mail => WithSighting(at, observed.Items.Select(item => item.ItemId)),
            InventoryContainer.Bags or InventoryContainer.Bank => WithStockSection(observed, at),
            _ => this
        };
    }

    RestockHistory WithStockSection(InventorySectionObserved observed, DateTimeOffset at)
    {
        if (observed.Completeness != SectionCompleteness.Complete || observed.Source is not { Length: > 0 } source) return this;
        var section = new RestockContainerObservation(observed.ImportBatchId, at, source, [.. observed.Items
            .Where(item => item.Quantity > 0).GroupBy(item => item.ItemId)
            .Select(group => new RestockStockQuantity(group.Key, group.Sum(item => (long)item.Quantity)))]);
        return observed.Container == InventoryContainer.Bags ? this with { PendingBags = section } : WithBank(section);
    }

    RestockHistory WithBank(RestockContainerObservation bank)
    {
        if (PendingBags is not { } bags || !bags.CanPairWith(bank)) return this;

        var stock = bags.PairWith(bank);
        // Frequent exports on one day must not crowd out the comparisons with earlier days.
        return this with
        {
            PendingBags = null,
            Stock = [.. Stock.Append(stock).GroupBy(snapshot => (snapshot.At.UtcDateTime.Date, snapshot.Source))
                .Select(day => day.OrderBy(snapshot => snapshot.At).Last())
                .OrderBy(snapshot => snapshot.At).ThenBy(snapshot => snapshot.Source, StringComparer.Ordinal).TakeLast(MaximumStockSnapshots)]
        };
    }

    RestockHistory WithSighting(DateTimeOffset at, IEnumerable<int> items)
    {
        var itemIds = items.Where(item => item > 0).Distinct().ToArray();
        if (itemIds.Length == 0) return this;
        var existing = Sightings.FirstOrDefault(sighting => sighting.At == at);
        var combined = new RestockMovementSighting(at, [.. (existing?.ItemIds ?? []).Union(itemIds)]);
        return this with
        {
            Sightings = [.. Sightings.Where(sighting => sighting.At != at).Append(combined)
                .OrderBy(sighting => sighting.At).TakeLast(MaximumSightings)]
        };
    }
}

public record RestockContainerObservation(ImportBatchId BatchId, DateTimeOffset At, string Source, RestockStockQuantity[] Items)
{
    static readonly TimeSpan MaximumSkew = TimeSpan.FromMinutes(5);

    internal bool CanPairWith(RestockContainerObservation other) =>
        BatchId == other.BatchId && Source == other.Source && (At - other.At).Duration() <= MaximumSkew;

    internal RestockStockSnapshot PairWith(RestockContainerObservation other)
    {
        var (beganAt, completedAt) = At <= other.At ? (At, other.At) : (other.At, At);
        return new(beganAt, completedAt, Source, [.. Items.Concat(other.Items).GroupBy(item => item.ItemId)
            .Select(group => new RestockStockQuantity(group.Key, group.Sum(item => item.Quantity)))]);
    }
}

public record RestockStockSnapshot(DateTimeOffset BeganAt, DateTimeOffset At, string Source, RestockStockQuantity[] Items);

public record RestockStockQuantity(int ItemId, long Quantity);

public record RestockMovementSighting(DateTimeOffset At, int[] ItemIds);
