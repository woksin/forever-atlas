using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Groups.Splits.Statement;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Market.Auctions.ListingReview;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Groups.Splits.Linking;

public record SplitLootCandidate(int ItemId, int SuggestedQuantity, bool FromOwnLoot, bool FromLootWindow, bool FromFarmSession);

public record SplitSaleCandidate(SplitSale Sale, AuctionMailRecordId? AuctionId, int? FarmCashIndex);

public record SplitVendorCandidate(int ItemId, long UnitCopper);

public record SplitExpiredAuction(AuctionMailRecordId AuctionId, int ItemId, int? Quantity, long? DepositCopper, DateTimeOffset ObservedAt);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record SplitCandidates(SplitLootCandidate[] Loot, SplitSaleCandidate[] Sales, SplitVendorCandidate[] Vendors, SplitExpiredAuction[] Expired)
{
    public static async Task<SplitCandidates> CandidatesForSplit(WorkspaceId workspaceId, GroupSplitId splitId, IReadModels models, CancellationToken token)
    {
        var split = await SplitQueries.Find(workspaceId, splitId, models, token);
        if (split is null || SplitQueries.IsSample(split) || split.ClosedAt is not null) return new([], [], [], []);
        var start = SplitSaleEvidence.Start(split);
        var farm = split.FarmSessionId is { } id ? await models.GetInstanceById<FarmSession>(id.Value).WaitAsync(token) : null;
        if (farm is not null && (farm.WorkspaceId != workspaceId || farm.CharacterId != split.CharacterId || farm.IsSample)) farm = null;
        return new(await LootFor(split, farm, start, models, token), await SalesFor(split, farm, start, models, token),
            await VendorsFor(split, models, token), await ExpiredFor(split, start, models, token));
    }

    static async Task<SplitLootCandidate[]> LootFor(GroupSplit split, FarmSession? farm, DateTimeOffset start, IReadModels models, CancellationToken token)
    {
        var own = await models.GetInstanceById<CharacterOwnLoot>(split.CharacterId.Value).WaitAsync(token);
        var receipts = own?.WorkspaceId == split.WorkspaceId ? own.Evidence.Rows.Where(row => row.At >= start).ToArray() : [];
        var windows = await models.Current<LootWindow>(row => row.WorkspaceId == split.WorkspaceId && row.Observation.ObservedAt >= start).WaitAsync(token);
        // Loot windows have no character id. They are candidates only when the banker's own loot corroborates them.
        var seen = windows.SelectMany(window => window.Observation.Sources.SelectMany(source => source.Items)
            .Where(item => receipts.Any(receipt => receipt.ItemId == item.ItemId && (receipt.At - window.Observation.ObservedAt).Duration() <= TimeSpan.FromSeconds(5))))
            .GroupBy(item => item.ItemId).ToDictionary(group => group.Key, group => group.Max(item => item.Quantity));
        var chat = receipts.GroupBy(row => row.ItemId).ToDictionary(group => group.Key, group => group.Count());
        var logged = farm?.Loot.ToDictionary(row => row.ItemId, row => row.Quantity) ?? [];
        var inPot = split.Items.Select(item => item.ItemId).ToHashSet();
        return [.. chat.Keys.Union(seen.Keys).Union(logged.Keys).Where(id => id > 0 && !inPot.Contains(id)).Order().Take(SplitChange.MaxRows)
            .Select(id => new SplitLootCandidate(id, Math.Min(SplitChange.MaxQuantity, Math.Max(logged.GetValueOrDefault(id), Math.Max(seen.GetValueOrDefault(id), chat.GetValueOrDefault(id)))),
                chat.ContainsKey(id), seen.ContainsKey(id), logged.ContainsKey(id)))];
    }

    static async Task<SplitSaleCandidate[]> SalesFor(GroupSplit split, FarmSession? farm, DateTimeOffset start, IReadModels models, CancellationToken token)
    {
        var auction = await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == split.WorkspaceId && row.CharacterId == split.CharacterId &&
            row.ObservedAt >= start && !row.IsPending && row.Kind == AuctionMailKind.Sale).WaitAsync(token);
        var auctions = auction.OrderByDescending(row => row.ObservedAt).Select(row => Candidate(SplitSaleEvidence.Auction(split, row), row.Id, null));
        var farmSales = (farm?.Cash ?? []).Select((_, index) => Candidate(SplitSaleEvidence.Farm(split, farm, index), null, index));
        var already = split.Sales.Select(sale => sale.Key).ToHashSet(StringComparer.Ordinal);
        var available = split.Items.ToDictionary(item => item.ItemId,
            item => item.Quantity - split.Sales.Where(sale => sale.ItemId == item.ItemId).Sum(sale => sale.Quantity));
        return [.. auctions.Concat(farmSales).OfType<SplitSaleCandidate>().Where(row => !already.Contains(row.Sale.Key) &&
            row.Sale.Quantity <= available.GetValueOrDefault(row.Sale.ItemId)).Take(SplitChange.MaxRows)];
    }

    static SplitSaleCandidate? Candidate(SplitSale? sale, AuctionMailRecordId? id, int? index) =>
        sale is not null && SplitSaleEvidence.Valid(sale) ? new(sale, id, index) : null;

    static async Task<SplitVendorCandidate[]> VendorsFor(GroupSplit split, IReadModels models, CancellationToken token)
    {
        var ids = split.Items.Select(item => ItemInfoId.For(split.WorkspaceId, item.ItemId)).ToArray();
        var captured = await models.Current<ItemInfo>(item => item.WorkspaceId == split.WorkspaceId && ids.Contains(item.Id)).WaitAsync(token);
        return [.. captured.Select(item => item.Observation).Where(item => item.VendorSellCopper is > 0)
            .Select(item => new SplitVendorCandidate(item.ItemId, item.VendorSellCopper!.Value))];
    }

    static async Task<SplitExpiredAuction[]> ExpiredFor(GroupSplit split, DateTimeOffset start, IReadModels models, CancellationToken token)
    {
        var returns = await models.Current<ReturnedAuctionMail>(row => row.WorkspaceId == split.WorkspaceId && row.CharacterId == split.CharacterId &&
            row.ObservedAt >= start && row.Kind == AuctionMailKind.Expired && !row.IsSample).WaitAsync(token);
        var posts = await models.GetInstanceById<ConfirmedAuctionPosts>(split.CharacterId.Value).WaitAsync(token);
        return [.. returns.Where(row => row.ItemId is { } item && split.Items.Any(pot => pot.ItemId == item) && split.Costs.All(cost => cost.Id != row.Id.Value))
            .OrderByDescending(row => row.ObservedAt).Take(SplitChange.MaxRows).Select(row => new SplitExpiredAuction(row.Id, row.ItemId!.Value, row.Quantity,
                Deposit(row, posts?.WorkspaceId == split.WorkspaceId ? posts.Posts : [], start), row.ObservedAt))];
    }

    static long? Deposit(ReturnedAuctionMail row, IEnumerable<ObservedAuctionPost> posts, DateTimeOffset start)
    {
        // Mail has no deposit amount. Show a suggestion only for an unambiguous observed post; the banker still confirms it.
        var candidates = posts.Where(post => post.ItemId == row.ItemId && post.Quantity == row.Quantity && post.PostedAt >= start &&
            post.PostedAt.AddHours(post.DurationHours) <= row.ObservedAt && post.PostedAt.AddHours(post.DurationHours + 2) >= row.ObservedAt).Take(2).ToArray();
        return candidates.Length == 1 && candidates[0].DepositCopper is { Value: > 0 and <= SplitChange.MaxCopper } deposit ? deposit.Value : null;
    }
}
