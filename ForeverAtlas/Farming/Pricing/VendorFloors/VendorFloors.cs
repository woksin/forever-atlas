using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.Pricing.VendorFloors;

public record LootVendorMinimum(long? TotalCopper, int UnpricedLines, DateTimeOffset? OldestObservationAt);

public record SessionVendorFloor(FarmSessionId SessionId, LootVendorMinimum Minimum);

/// <summary>The observed floor for recorded unsold loot. This is independent of session estimates and realized cash.</summary>
[ReadModel]
public record FarmVendorFloors(LootVendorMinimum Account, IEnumerable<SessionVendorFloor> Sessions)
{
    public static ISubject<FarmVendorFloors> FarmVendorFloorsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<FarmSession>(session => session.WorkspaceId == workspaceId)
            .CombineLatest(ObservedVendorFloor.Observe(workspaceId, models), Calculate)
            .AsLiveQuery();

    static FarmVendorFloors Calculate(IEnumerable<FarmSession> sessions, IEnumerable<ObservedVendorFloor> observations)
    {
        var quotes = observations.ToDictionary(item => item.Quote.ItemId, item => item.Quote);
        var sessionFloors = sessions.Where(session => !session.IsSample)
            .Select(session => new SessionVendorFloor(session.Id, ValueLoot(session.Loot, quotes)))
            .ToArray();
        return new(Summarize(sessionFloors.Select(session => session.Minimum)), sessionFloors);
    }

    static LootVendorMinimum ValueLoot(IEnumerable<FarmLootLine> loot, IReadOnlyDictionary<int, VendorFloorQuote> quotes) =>
        Summarize(loot.Where(line => line.Quantity > line.SoldQuantity).Select(line =>
        {
            var quote = quotes.GetValueOrDefault(line.ItemId);
            var total = quote?.TotalFor((long)line.Quantity - line.SoldQuantity);
            return total is null ? new LootVendorMinimum(null, 1, null) : new(total, 0, quote?.ObservedAt);
        }));

    static LootVendorMinimum Summarize(IEnumerable<LootVendorMinimum> minimums)
    {
        var rows = minimums.ToArray();
        var oldest = rows.Min(row => row.OldestObservationAt);
        var total = rows.Sum(row => (decimal)(row.TotalCopper ?? 0));
        var hasUnrepresentableSubtotal = rows.Any(row => row is { TotalCopper: null, OldestObservationAt: not null });
        var canShowTotal = !hasUnrepresentableSubtotal && oldest is not null && total <= VendorFloorQuote.MaxSafeCopper;
        return new(canShowTotal ? (long)total : null, rows.Sum(row => row.UnpricedLines), oldest);
    }
}
