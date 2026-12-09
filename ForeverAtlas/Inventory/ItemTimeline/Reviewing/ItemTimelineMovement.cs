using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.ItemTimeline.Reviewing;

/// <summary>Item-specific records already available to Inventory, Ledger and Market. Only direct actions have a signed location quantity.</summary>
internal sealed record ItemTimelineMovement(CharacterId CharacterId, ItemTimelineEvidence Evidence, long? BagDelta = null, long? AuctionDelta = null, long? MailboxDelta = null)
{
    internal long? DeltaAt(ItemTimelineLocation location) => location switch
    {
        ItemTimelineLocation.Bags => BagDelta,
        ItemTimelineLocation.Auctions => AuctionDelta,
        ItemTimelineLocation.Mail => MailboxDelta,
        _ => null
    };

    internal static IObservable<ItemTimelineMovement[]> Observe(WorkspaceId workspaceId, int itemId, IReadModels models) =>
        Observable.CombineLatest(Mail(workspaceId, itemId, models), Auctions(workspaceId, itemId, models),
            models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
            models.Observe<FarmSession>(row => row.WorkspaceId == workspaceId && !row.IsSample && row.CharacterId != null),
            (mail, auctions, books, sessions) => (ItemTimelineMovement[])[.. mail, .. auctions, .. Journalator(books, itemId), .. FarmSales(sessions, itemId)]);

    static IObservable<IEnumerable<ItemTimelineMovement>> Mail(WorkspaceId workspaceId, int itemId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == workspaceId),
            models.Observe<OwnMailTransfer>(transfer => transfer.WorkspaceId == workspaceId),
            (outgoing, transfers) => MailMovements(outgoing, transfers, itemId));

    static IEnumerable<ItemTimelineMovement> MailMovements(IEnumerable<CharacterOutgoingMail> outgoing, IEnumerable<OwnMailTransfer> transfers, int itemId)
    {
        var receipts = transfers.ToArray();
        var completed = receipts.Select(transfer => (transfer.Sender, transfer.Receipt.RecordId)).ToHashSet();
        var sends = outgoing.SelectMany(mail => mail.Records.Where(record => !completed.Contains((mail.Id, record.RecordId)))
            .Select(record => Sent(mail.Id, record.SentAt, record.Items.Where(item => item.ItemId == itemId).Sum(item => (long)item.Quantity))))
            .Where(movement => movement.Evidence.Quantity > 0);
        return sends.Concat(receipts.SelectMany(transfer => PickedUp(transfer, itemId)));
    }

    static ItemTimelineMovement Sent(CharacterId sender, DateTimeOffset at, long count) =>
        new(sender, new(ItemTimelineEvidenceKind.MailSent, at, count), BagDelta: -count);

    static IEnumerable<ItemTimelineMovement> PickedUp(OwnMailTransfer transfer, int itemId)
    {
        var receipt = transfer.Receipt;
        var count = receipt.Items.Where(item => item.ItemId == itemId).Sum(item => (long)item.Quantity);
        if (count <= 0) yield break;
        yield return Sent(transfer.Sender, receipt.SentAt, count);
        yield return new(transfer.Recipient, new(ItemTimelineEvidenceKind.MailPickedUp, receipt.CompletedAt, count), count, MailboxDelta: -count);
    }

    static IObservable<IEnumerable<ItemTimelineMovement>> Auctions(WorkspaceId workspaceId, int itemId, IReadModels models)
    {
        var item = new ItemKey(itemId);
        return Observable.CombineLatest(
            models.Observe<ObservedListingLog>(row => row.WorkspaceId == workspaceId && !row.IsSample),
            models.Observe<AuctionMailOutcome>(row => row.WorkspaceId == workspaceId && row.ItemId == item && !row.IsSample),
            models.Observe<ReturnedAuctionMail>(row => row.WorkspaceId == workspaceId && row.ItemId == itemId && !row.IsSample),
            (logs, invoices, returns) => ListingSightings(logs, itemId).Concat(invoices.Select(Invoice)).Concat(returns.Select(Return)));
    }

    static IEnumerable<ItemTimelineMovement> ListingSightings(IEnumerable<ObservedListingLog> logs, int itemId) =>
        logs.SelectMany(log => log.Listings.Where(listing => listing.ItemId == itemId).Select(listing =>
            new ItemTimelineMovement(log.Id, new(ItemTimelineEvidenceKind.ListingFirstSeen, listing.FirstSeenAt, listing.Quantity))));

    static ItemTimelineMovement Invoice(AuctionMailOutcome mail) => new(mail.CharacterId, new(mail.Kind switch
    {
        AuctionMailKind.Purchase => ItemTimelineEvidenceKind.AuctionPurchaseInvoiceSeen,
        _ when mail.IsPending => ItemTimelineEvidenceKind.PendingAuctionSaleSeen,
        _ => ItemTimelineEvidenceKind.AuctionSaleInvoiceSeen
    }, mail.ObservedAt, mail.Quantity));

    static ItemTimelineMovement Return(ReturnedAuctionMail mail) => new(mail.CharacterId, new(mail.Kind == AuctionMailKind.Expired
        ? ItemTimelineEvidenceKind.AuctionExpiryMailSeen : ItemTimelineEvidenceKind.AuctionCancellationMailSeen, mail.ObservedAt, null));

    static IEnumerable<ItemTimelineMovement> Journalator(IEnumerable<JournalatorLogBook> books, int itemId) =>
        books.SelectMany(book => book.Logs.SelectMany(log => log.Rows.Where(row => row.ItemId == itemId)
            .Select(row => (log.CharacterId, Row: row))))
            .DistinctBy(entry => (entry.CharacterId, entry.Row.Key))
            .Select(entry => Logged(entry.CharacterId, entry.Row));

    // Session cash uses the time the sale was recorded, not necessarily the time the items left bags.
    static IEnumerable<ItemTimelineMovement> FarmSales(IEnumerable<FarmSession> sessions, int itemId) =>
        sessions.SelectMany(session => session.Cash.Where(cash => cash.Kind == FarmCashKind.Sale && cash.ItemId == itemId)
            .Select(cash => new ItemTimelineMovement(session.CharacterId!,
                new(ItemTimelineEvidenceKind.FarmSaleRecorded, cash.At, cash.Quantity))));

    static ItemTimelineMovement Logged(CharacterId character, JournalatorLogRow row)
    {
        var kind = EvidenceKind(row.Kind);
        var evidence = new ItemTimelineEvidence(kind, row.At, row.Quantity);
        if (row.Quantity is not > 0) return new(character, evidence);

        var count = (long)row.Quantity.Value;
        return kind switch
        {
            ItemTimelineEvidenceKind.VendorSale => new(character, evidence, BagDelta: -count),
            ItemTimelineEvidenceKind.VendorPurchase => new(character, evidence, BagDelta: count),
            ItemTimelineEvidenceKind.AuctionPosted => new(character, evidence, BagDelta: -count, AuctionDelta: count),
            ItemTimelineEvidenceKind.AuctionSaleLogged => new(character, evidence, AuctionDelta: -count),
            _ => new(character, evidence)
        };
    }

    static ItemTimelineEvidenceKind EvidenceKind(JournalatorRowKind kind) => kind switch
    {
        JournalatorRowKind.VendorSale => ItemTimelineEvidenceKind.VendorSale,
        JournalatorRowKind.VendorPurchase => ItemTimelineEvidenceKind.VendorPurchase,
        JournalatorRowKind.AuctionPosted => ItemTimelineEvidenceKind.AuctionPosted,
        JournalatorRowKind.AuctionSale => ItemTimelineEvidenceKind.AuctionSaleLogged,
        JournalatorRowKind.AuctionPurchase => ItemTimelineEvidenceKind.AuctionPurchaseLogged,
        JournalatorRowKind.AuctionExpired => ItemTimelineEvidenceKind.AuctionExpiryLogged,
        JournalatorRowKind.AuctionCancelled => ItemTimelineEvidenceKind.AuctionCancellationLogged,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
