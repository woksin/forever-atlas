using System.Globalization;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using Cratis.Chronicle.Events.Constraints;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Linking;

public enum SplitSaleSource
{
    AuctionMail,
    FarmSession,
    CapturedVendor,
    TypedVendor,
    FarmVendor
}

public record SplitSale(string Key, SplitSaleSource Source, int ItemId, int Quantity, long GrossCopper, long FeeCopper, long ReturnedDepositCopper)
{
    internal bool IsVendor => Source is SplitSaleSource.CapturedVendor or SplitSaleSource.TypedVendor or SplitSaleSource.FarmVendor;
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record LinkGroupSplitSale(WorkspaceId WorkspaceId, GroupSplitId SplitId, AuctionMailRecordId? AuctionId, int? FarmCashIndex,
    Guid? VendorSaleId, int? ItemId, int? Quantity, long? TypedVendorCopper) : IGroupSplitCommand
{
    [Unprotected("Sale evidence is an advisory snapshot copied only on confirmation; the split and workspace are protected reads.")]
    public async Task<Result<IEnumerable<object>, ValidationResult>> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split,
        IReadModels models, CancellationToken token)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        var sale = await Resolve(split!, models, token);
        if (sale is null || !SplitSaleEvidence.Valid(sale)) return SplitChange.Error("Choose a confirmed sale for this split or enter vendor proceeds.");
        if (split!.Sales.Any(row => row.Key == sale.Key)) return SplitChange.NoChange();
        var item = split.Items.SingleOrDefault(row => row.ItemId == sale.ItemId);
        if (item is null || sale.Quantity > item.Quantity - split.Sales.Where(row => row.ItemId == sale.ItemId).Sum(row => row.Quantity))
            return SplitChange.Error("This sale exceeds the unsold quantity in the pot.");
        if (split.Sales.Length >= SplitChange.MaxRows) return SplitChange.Error("This split has reached its sale limit.");
        return SplitChange.Fact(new GroupSplitSaleLinked(sale));
    }

    async Task<SplitSale?> Resolve(GroupSplit split, IReadModels models, CancellationToken token)
    {
        if (AuctionId is not null && VendorSaleId is null && FarmCashIndex is null)
            return SplitSaleEvidence.Auction(split, await models.GetInstanceById<AuctionMailOutcome>(AuctionId.Value).WaitAsync(token));
        if (FarmCashIndex is >= 0 && AuctionId is null && VendorSaleId is null && split.FarmSessionId is { } farmId)
            return SplitSaleEvidence.Farm(split, await models.GetInstanceById<FarmSession>(farmId.Value).WaitAsync(token), FarmCashIndex.Value);
        if (VendorSaleId is not { } vendor || vendor == Guid.Empty || AuctionId is not null || FarmCashIndex is not null ||
            ItemId is not > 0 || Quantity is not (> 0 and <= SplitChange.MaxQuantity)) return null;

        if (TypedVendorCopper is { } typed)
            return new($"vendor:{vendor:N}", SplitSaleSource.TypedVendor, ItemId.Value, Quantity.Value, typed, 0, 0);
        var captured = await models.GetInstanceById<ItemInfo>(ItemInfoId.For(WorkspaceId, ItemId.Value).Value).WaitAsync(token);
        return captured?.Observation.VendorSellCopper is > 0 && captured.WorkspaceId == WorkspaceId
            ? new($"vendor:{vendor:N}", SplitSaleSource.CapturedVendor, ItemId.Value, Quantity.Value,
                (long)captured.Observation.VendorSellCopper.Value * Quantity.Value, 0, 0)
            : null;
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record UnlinkGroupSplitSale(WorkspaceId WorkspaceId, GroupSplitId SplitId, string Key) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        return split!.Sales.Any(sale => sale.Key == Key) ? SplitChange.Fact(new GroupSplitSaleUnlinked(Key)) : SplitChange.NoChange();
    }
}

internal static class SplitSaleEvidence
{
    internal static bool Valid(SplitSale sale) => sale is { ItemId: > 0, Quantity: > 0 and <= SplitChange.MaxQuantity,
        GrossCopper: > 0 and <= SplitChange.MaxCopper, ReturnedDepositCopper: >= 0 and <= SplitChange.MaxCopper, FeeCopper: >= 0 } &&
        sale.FeeCopper <= sale.GrossCopper && ValidKey(sale);

    static bool ValidKey(SplitSale sale)
    {
        if (!SplitChange.Plain(sale.Key, 80)) return false;
        var parts = sale.Key.Split(':');
        if (parts.Length < 2 || !Guid.TryParseExact(parts[1], "N", out var id) || id == Guid.Empty) return false;
        return sale.Source switch
        {
            SplitSaleSource.AuctionMail => parts is ["auction", _],
            SplitSaleSource.CapturedVendor or SplitSaleSource.TypedVendor => parts is ["vendor", _],
            SplitSaleSource.FarmSession or SplitSaleSource.FarmVendor => parts is ["farm", _, var index] &&
                int.TryParse(index, NumberStyles.None, CultureInfo.InvariantCulture, out _),
            _ => false
        };
    }

    internal static DateTimeOffset Start(GroupSplit split) => new Ledger.Gdkp.GdkpRaidDate(split.Date).ToLedgerDate();

    internal static SplitSale? Auction(GroupSplit split, AuctionMailOutcome? auction) =>
        auction is { Kind: AuctionMailKind.Sale, IsPending: false, IsSample: false, ItemId: { } item, Quantity: > 0 } &&
        auction.WorkspaceId == split.WorkspaceId && auction.CharacterId == split.CharacterId && auction.ObservedAt >= Start(split)
            ? new($"auction:{auction.Id.Value:N}", SplitSaleSource.AuctionMail, item.Value, auction.Quantity.Value,
                auction.GrossCopper, auction.FeeCopper, auction.DepositCopper)
            : null;

    internal static SplitSale? Farm(GroupSplit split, FarmSession? farm, int index)
    {
        if (farm is null || farm.Id != split.FarmSessionId || farm.WorkspaceId != split.WorkspaceId || farm.CharacterId != split.CharacterId || farm.IsSample)
            return null;
        var cash = farm.Cash.ElementAtOrDefault(index);
        return cash is { Kind: FarmCashKind.Sale, ItemId: > 0, Quantity: > 0 }
            ? new($"farm:{farm.Id.Value:N}:{index.ToString(CultureInfo.InvariantCulture)}",
                cash.Channel == FarmSaleChannel.Vendor ? SplitSaleSource.FarmVendor : SplitSaleSource.FarmSession,
                cash.ItemId.Value, cash.Quantity.Value, cash.Amount.Value, 0, 0)
            : null;
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-sale-linked")]
public record GroupSplitSaleLinked(SplitSale Sale);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-sale-unlinked")]
public record GroupSplitSaleUnlinked(string Key);
