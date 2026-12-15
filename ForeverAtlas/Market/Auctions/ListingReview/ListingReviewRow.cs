using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Auctions.ListingReview;

public enum ListingAskBand
{
    Below,
    At,
    Above,
    NoMarket
}

/// <summary>Counts for one item and character, grouped by either listing duration or ask band.</summary>
[ReadModel]
public record ListingReviewRow(
    string Id, CharacterId CharacterId, CharacterName Character, int ItemId, int? DurationHours, ListingAskBand? AskBand,
    int Sold, int Expired, int Cancelled, int Unknown, int Active, decimal? SellThrough)
{
    public static async Task<IEnumerable<ListingReviewRow>> ReviewListings(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false }) return [];
        var logs = await models.Current<ConfirmedAuctionPosts>(row => row.WorkspaceId == workspaceId);
        var posts = logs.SelectMany(row => row.Posts.Select(post => new ListingOutcomeMath.Posting(row.Id, row.Character, post))).ToArray();
        if (posts.Length == 0) return [];

        var invoicesTask = models.Current<AuctionMailOutcome>(row => row.WorkspaceId == workspaceId && !row.IsSample);
        var returnsTask = models.Current<ReturnedAuctionMail>(row => row.WorkspaceId == workspaceId && !row.IsSample);
        var itemsTask = models.Current<ItemInfo>(row => row.WorkspaceId == workspaceId);
        var journalTask = models.GetInstanceById<JournalatorLogBook>(workspaceId.Value);
        await Task.WhenAll(invoicesTask, returnsTask, itemsTask, journalTask);

        var mail = Mail(await invoicesTask, await returnsTask, await itemsTask, (await journalTask)?.Logs ?? []);
        return ListingOutcomeMath.Summarize(posts, mail, clock.GetUtcNow());
    }

    static IEnumerable<ListingOutcomeMath.Mail> Mail(
        IEnumerable<AuctionMailOutcome> invoices, IEnumerable<ReturnedAuctionMail> returns,
        IEnumerable<ItemInfo> items, IEnumerable<JournalatorCharacterLog> journal)
    {
        var names = AuctionOutcomeHistory.IdsByName(items.Select(row => (ItemName: (string?)row.Observation.Name, ItemId: (int?)row.Observation.ItemId))
            .Concat(journal.SelectMany(log => log.Rows).Select(row => (row.ItemName, row.ItemId)))
            .Concat(invoices.Select(row => (row.ItemName, row.ItemId?.Value)))
            .Concat(returns.Select(row => (row.ItemName, row.ItemId))));
        return invoices.Where(row => row.Kind == AuctionMailKind.Sale).Select(row => new ListingOutcomeMath.Mail(
                row.CharacterId, row.Kind, row.ItemId?.Value ?? ResolveName(row.ItemName, names), row.Quantity, row.ObservedAt))
            .Concat(returns.Select(row => new ListingOutcomeMath.Mail(row.CharacterId, row.Kind, row.ItemId, row.Quantity, row.ObservedAt)));
    }

    static int? ResolveName(string? name, IReadOnlyDictionary<string, int> names) =>
        names.TryGetValue(AuctionOutcomeHistory.NameKey(name), out var id) ? id : null;
}
