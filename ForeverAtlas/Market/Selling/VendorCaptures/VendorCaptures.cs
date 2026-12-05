using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.VendorCaptures;

public record CapturedStackValue(
    CharacterId CharacterId, string CharacterName, int ItemId, string ItemName, string Location, int StackNumber, int Quantity,
    long? VendorUnitCopper, long? VendorStackCopper, DateTimeOffset? ObservedAt, string Knowledge,
    long? AuctionUnitCopper, long? AuctionNetCopper, DateTimeOffset? AuctionObservedAt, bool HasClaims, bool IsBound, bool VendorBeatsNet);

/// <summary>What the client reported for these stacks, not a catalog fallback or a sell recommendation.</summary>
[ReadModel]
public record VendorCaptureReport(CapturedStackValue[] Rows, int TotalStacks, int UnknownStacks, long UnknownUnits)
{
    const int MaximumShown = 200;

    public static async Task<VendorCaptureReport> VendorCapturesForStock(
        WorkspaceId workspaceId, string? marketKey, int? itemId, IReadModels models, TimeProvider clock)
    {
        if (itemId is <= 0 || (itemId is null && string.IsNullOrWhiteSpace(marketKey))) return new([], 0, 0, 0);
        var rows = (await SellAdvice.ForVendorCaptures(workspaceId, new(marketKey, itemId), models, clock)).Select(ValueOf).ToArray();
        var unknown = rows.Where(row => row.VendorUnitCopper is null).ToArray();
        return new([.. rows.OrderByDescending(row => row.VendorBeatsNet).ThenByDescending(row => row.VendorUnitCopper.HasValue)
            .ThenBy(row => row.CharacterName, StringComparer.Ordinal).ThenBy(row => row.ItemId).ThenBy(row => row.StackNumber).Take(MaximumShown)],
            rows.Length, unknown.Length, unknown.Sum(row => (long)row.Quantity));
    }

    static CapturedStackValue ValueOf(SellAdvice row)
    {
        var vendor = row.Vendor?.UnitCopper;
        var stack = vendor is { } unit && unit <= SellValuation.MaxSafeCopper / row.Quantity ? unit * row.Quantity : (long?)null;
        var net = row.AfterCutCopper - row.Fees?.DepositCopper;
        return new(row.CharacterId, row.CharacterName, row.ItemId, row.ItemName, row.Location, row.StackNumber, row.Quantity,
            vendor, stack, row.StockObservedAt, row.StockKnowledge, row.AuctionUnitCopper, net, row.Auction?.ObservedAt,
            row.Protection.IsProtected || row.Stock?.HasClaims is true, row.IsBound, !row.IsBound && row.CacheReasonCode == "beats-net" && vendor is > 0);
    }
}
