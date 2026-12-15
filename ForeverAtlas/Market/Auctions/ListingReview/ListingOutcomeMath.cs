using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Market.Auctions.ListingReview;

internal static class ListingOutcomeMath
{
    const int MinimumSettledListings = 5;
    static readonly TimeSpan _returnGrace = TimeSpan.FromDays(30);
    static readonly TimeSpan _retention = TimeSpan.FromDays(120);

    internal sealed record Posting(CharacterId CharacterId, CharacterName Character, ObservedAuctionPost Post);

    internal sealed record Mail(CharacterId CharacterId, AuctionMailKind Kind, int? ItemId, int? Quantity, DateTimeOffset FirstSeenAt);

    /// <summary>Distinct posts within the review window, so the per-character log stays bounded.</summary>
    internal static IEnumerable<ObservedAuctionPost> DistinctPosts(CharacterId characterId, IEnumerable<ObservedAuctionPost> posts, DateTimeOffset observedAt) =>
        posts.Where(post => post.PostedAt >= observedAt - _retention).DistinctBy(post => FullPostKey(characterId, post));

    internal static ListingReviewRow[] Summarize(IEnumerable<Posting> posts, IEnumerable<Mail> mail, DateTimeOffset now)
    {
        var byListing = mail.Where(outcome => outcome.ItemId is > 0 && outcome.Quantity is > 0 && outcome.FirstSeenAt <= now)
            .ToLookup(outcome => (outcome.CharacterId, outcome.ItemId!.Value, outcome.Quantity!.Value));
        var groups = posts.Where(row => row.Post.PostedAt <= now)
            .DistinctBy(row => FullPostKey(row.CharacterId, row.Post))
            .GroupBy(row => (row.CharacterId, row.Post.ItemId, row.Post.Quantity));
        var matched = groups.SelectMany(group => Match(group, byListing[group.Key], now));

        return [.. matched.GroupBy(row => (row.Posting.CharacterId, row.Posting.Post.ItemId))
            .SelectMany(SummarizeItem)
            .OrderBy(row => row.Character.Value, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.CharacterId.Value)
            .ThenBy(row => row.ItemId).ThenByDescending(row => row.DurationHours.HasValue)
            .ThenBy(row => row.DurationHours).ThenBy(row => row.AskBand)];
    }

    static (CharacterId, DateTimeOffset, int, int, Copper?, Copper?, Copper?, int) FullPostKey(CharacterId characterId, ObservedAuctionPost post) =>
        (characterId, post.PostedAt, post.ItemId, post.Quantity, post.StartCopper, post.BuyoutCopper, post.DepositCopper, post.DurationHours);

    static IEnumerable<Matched> Match(IEnumerable<Posting> posts, IEnumerable<Mail> mail, DateTimeOffset now)
    {
        var sales = new Queue<Mail>(mail.Where(row => row.Kind == AuctionMailKind.Sale).OrderBy(row => row.FirstSeenAt));
        var returns = new Queue<Mail>(mail.Where(row => row.Kind is AuctionMailKind.Expired or AuctionMailKind.Cancelled)
            .OrderBy(row => row.FirstSeenAt).ThenBy(row => row.Kind));
        foreach (var posting in posts.OrderBy(row => row.Post.PostedAt).ThenBy(row => row.Post.DurationHours)
            .ThenBy(row => row.Post.StartCopper?.Value).ThenBy(row => row.Post.BuyoutCopper?.Value).ThenBy(row => row.Post.DepositCopper?.Value))
        {
            var post = posting.Post;
            var duration = TimeSpan.FromHours(post.DurationHours);
            var kind = TakeOutcome(post.PostedAt, duration, sales, returns);
            yield return new(posting, kind, kind is null && now - post.PostedAt < duration);
        }
    }

    static AuctionMailKind? TakeOutcome(DateTimeOffset postedAt, TimeSpan duration, Queue<Mail> sales, Queue<Mail> returns)
    {
        // First seen is an upper bound on when the outcome happened, not a sale timestamp.
        var sale = FirstSeenAfter(sales, postedAt);
        var returned = FirstSeenAfter(returns, postedAt);
        var window = duration + _returnGrace;
        if (sale is not null && sale.FirstSeenAt - postedAt > window) sale = null;
        if (returned is not null && returned.FirstSeenAt - postedAt > window) returned = null;
        if (returned is not null && (sale is null || returned.FirstSeenAt < sale.FirstSeenAt)) return returns.Dequeue().Kind;
        return sale is not null ? sales.Dequeue().Kind : null;
    }

    static Mail? FirstSeenAfter(Queue<Mail> mail, DateTimeOffset postedAt)
    {
        while (mail.TryPeek(out var next) && next.FirstSeenAt <= postedAt) mail.Dequeue();
        return mail.TryPeek(out var candidate) ? candidate : null;
    }

    static IEnumerable<ListingReviewRow> SummarizeItem(IEnumerable<Matched> rows)
    {
        var matches = rows.ToArray();
        return matches.GroupBy(row => row.Posting.Post.DurationHours).Select(group => Count(group, group.Key, null))
            .Concat(matches.GroupBy(row => AskBand(row.Posting.Post)).Where(group => group.Key.HasValue)
                .Select(group => Count(group, null, group.Key)));
    }

    static ListingAskBand? AskBand(ObservedAuctionPost post)
    {
        if (post.LowestAskCopper is not { Value: > 0 } market) return ListingAskBand.NoMarket;
        if (post.BuyoutCopper is not { Value: > 0 } buyout) return null;
        var relative = buyout.Value / ((decimal)market.Value * post.Quantity);
        return relative < 0.98m ? ListingAskBand.Below : relative > 1.02m ? ListingAskBand.Above : ListingAskBand.At;
    }

    static ListingReviewRow Count(IEnumerable<Matched> rows, int? duration, ListingAskBand? band)
    {
        var group = rows.ToArray();
        var listing = group[0].Posting;
        var sold = group.Count(row => row.Kind == AuctionMailKind.Sale);
        var expired = group.Count(row => row.Kind == AuctionMailKind.Expired);
        var cancelled = group.Count(row => row.Kind == AuctionMailKind.Cancelled);
        var active = group.Count(row => row.Active);
        var settled = sold + expired + cancelled;
        return new($"{listing.CharacterId.Value:N}/{listing.Post.ItemId}/{duration}/{band}", listing.CharacterId, listing.Character, listing.Post.ItemId,
            duration, band, sold, expired, cancelled, group.Length - settled - active, active,
            settled >= MinimumSettledListings ? (decimal)sold / settled : null);
    }

    sealed record Matched(Posting Posting, AuctionMailKind? Kind, bool Active);
}
