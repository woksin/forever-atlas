using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.AuctionMail;

/// <summary>
/// The outcome of one auction house invoice mail. The signed amount is the net proceeds of a sale or, negative, the cost of a purchase.
/// The first observation of a mail stands; the same mail in a later import changes nothing.
/// </summary>
[ReadModel]
public record AuctionMailOutcome(
    AuctionMailRecordId Id,
    WorkspaceId WorkspaceId,
    CharacterId CharacterId,
    AuctionMailKind Kind,
    string? ItemName,
    int? Quantity,
    long GrossCopper,
    long DepositCopper,
    long FeeCopper,
    long SignedCopper,
    bool IsPending,
    DateTimeOffset ObservedAt,
    bool IsSample = false)
{
    public static AuctionMailOutcome? Reduce(WorkspaceItemRemoved removed, AuctionMailOutcome? current) => null;
    public static AuctionMailOutcome? Reduce(AuctionMailRecordRemovedWithWorkspace removed, AuctionMailOutcome? current) => null;

    public ItemKey? ItemId { get; init; }

    public DateTimeOffset? MailExpiresAt { get; init; }

    public static AuctionMailOutcome Reduce(PersonalAuctionSaleObserved sale, AuctionMailOutcome? current, EventContext context) =>
        current ?? new(
            new AuctionMailRecordId(Guid.Parse(context.EventSourceId.Value)),
            sale.WorkspaceId,
            sale.CharacterId,
            AuctionMailKind.Sale,
            sale.ItemName,
            sale.Quantity,
            sale.Gross.Value,
            sale.Deposit.Value,
            sale.Fee.Value,
            sale.Net.Value,
            sale.IsPending,
            sale.ObservedAt,
            sale.IsDemo) { ItemId = sale.ItemId is { } item ? new(item) : null, MailExpiresAt = sale.MailExpiresAt };

    public static AuctionMailOutcome Reduce(PersonalAuctionPurchaseObserved purchase, AuctionMailOutcome? current, EventContext context) =>
        current ?? new(
            new AuctionMailRecordId(Guid.Parse(context.EventSourceId.Value)),
            purchase.WorkspaceId,
            purchase.CharacterId,
            AuctionMailKind.Purchase,
            purchase.ItemName,
            purchase.Quantity,
            purchase.Cost.Value,
            0,
            0,
            -purchase.Cost.Value,
            false,
            purchase.ObservedAt,
            purchase.IsDemo) { ItemId = purchase.ItemId is { } item ? new(item) : null, MailExpiresAt = purchase.MailExpiresAt };
}
