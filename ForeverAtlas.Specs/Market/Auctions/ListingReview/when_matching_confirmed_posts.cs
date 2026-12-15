using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Auctions.ListingReview;

namespace ForeverAtlas.Specs.Market.Auctions.ListingReview;

public class when_matching_confirmed_posts : Specification
{
    readonly CharacterId _owner = new(Guid.NewGuid());
    readonly CharacterId _alt = new(Guid.NewGuid());
    readonly DateTimeOffset _postedAt = DateTimeOffset.UnixEpoch.AddDays(100);
    ListingOutcomeMath.Posting[] _posts = null!;
    ListingOutcomeMath.Mail[] _mail = null!;
    ListingReviewRow[] _rows = null!;

    void Establish()
    {
        _posts = [
            Post(1, 24, _postedAt.AddHours(1)), Post(1, 12, _postedAt),
            Post(2, 24, _postedAt), Post(3, 24, _postedAt), Post(4, 24, _postedAt),
            Post(5, 48, _postedAt.AddDays(39)),
            Post(6, 24, _postedAt), Post(6, 12, _postedAt.AddDays(34))
        ];
        _mail = [
            new(_owner, AuctionMailKind.Sale, 1, 10, _postedAt.AddHours(2)),
            new(_owner, AuctionMailKind.Expired, 2, 10, _postedAt.AddDays(31)),
            new(_owner, AuctionMailKind.Cancelled, 3, 10, _postedAt.AddHours(1)),
            new(_owner, AuctionMailKind.Expired, 4, 10, _postedAt.AddDays(31).AddSeconds(1)),
            new(_owner, AuctionMailKind.Sale, 4, 10, _postedAt),
            new(_owner, AuctionMailKind.Sale, 4, null, _postedAt.AddHours(1)),
            new(_owner, AuctionMailKind.Sale, null, 10, _postedAt.AddHours(1)),
            new(_owner, AuctionMailKind.Sale, 4, 9, _postedAt.AddHours(1)),
            new(_alt, AuctionMailKind.Sale, 4, 10, _postedAt.AddHours(1)),
            new(_owner, AuctionMailKind.Sale, 6, 10, _postedAt.AddDays(34).AddHours(5))
        ];
    }

    void Because() => _rows = ListingOutcomeMath.Summarize(_posts, _mail, _postedAt.AddDays(40));

    [Fact] void should_assign_the_sale_to_the_earliest_post_only() =>
        (Duration(1, 12).Sold, Duration(1, 24).Sold, Duration(1, 24).Unknown).ShouldEqual((1, 0, 1));

    [Fact] void should_count_an_expired_return_seen_on_the_grace_boundary() => Duration(2, 24).Expired.ShouldEqual(1);

    [Fact] void should_count_a_cancel_seen_before_expiry() => Duration(3, 24).Cancelled.ShouldEqual(1);

    [Fact] void should_leave_an_ended_listing_without_eligible_mail_unknown() => Duration(4, 24).Unknown.ShouldEqual(1);

    [Fact] void should_leave_an_unmatched_listing_with_time_remaining_active() => Duration(5, 48).Active.ShouldEqual(1);

    [Fact] void should_not_give_a_sale_seen_after_the_window_to_an_earlier_post() =>
        (Duration(6, 24).Unknown, Duration(6, 24).Sold, Duration(6, 12).Sold).ShouldEqual((1, 0, 1));

    ListingReviewRow Duration(int itemId, int hours) => _rows.Single(row => row.ItemId == itemId && row.DurationHours == hours);

    ListingOutcomeMath.Posting Post(int itemId, int hours, DateTimeOffset at) => new(_owner, new("Seller"), new()
    {
        ItemId = itemId, Quantity = 10, DurationHours = hours, PostedAt = at, BuyoutCopper = 1000, LowestAskCopper = 100
    });
}
