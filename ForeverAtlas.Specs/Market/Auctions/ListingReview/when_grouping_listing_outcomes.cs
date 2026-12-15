using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Auctions.ListingReview;

namespace ForeverAtlas.Specs.Market.Auctions.ListingReview;

public class when_grouping_listing_outcomes : Specification
{
    readonly CharacterId _owner = new(Guid.NewGuid());
    readonly CharacterId _alt = new(Guid.NewGuid());
    readonly DateTimeOffset _postedAt = DateTimeOffset.UnixEpoch.AddDays(100);
    ListingOutcomeMath.Posting[] _posts = null!;
    ListingOutcomeMath.Mail[] _mail = null!;
    ListingReviewRow[] _rows = null!;

    void Establish()
    {
        var first = Post(979, 100, 0);
        _posts = [
            first, first with { Post = first.Post with { LowestAskCopper = 110 } },
            Post(980, 100, 1), Post(1020, 100, 2), Post(1021, 100, 3), Post(1000, null, 4),
            Post(1000, null, 5, quantity: 5), first with { CharacterId = _alt },
            first with { CharacterId = _alt, Post = first.Post with { StartCopper = 900 } },
            .. Enumerable.Range(6, 4).Select(hour => Post(1000, 100, hour, 48))
        ];
        _mail = [.. Enumerable.Range(0, 5).Select(hour => new ListingOutcomeMath.Mail(_owner,
                hour < 4 ? AuctionMailKind.Sale : AuctionMailKind.Cancelled, 1, 10, _postedAt.AddHours(hour).AddMinutes(1))),
            .. Enumerable.Range(6, 5).Select(hour => new ListingOutcomeMath.Mail(_owner,
                AuctionMailKind.Expired, 1, 10, _postedAt.AddHours(hour + 48)))];
    }

    void Because() => _rows = ListingOutcomeMath.Summarize(_posts, _mail, _postedAt.AddDays(3));

    [Fact] void should_deduplicate_the_full_post_key_without_collapsing_characters() =>
        (Duration(_owner, 24).Unknown, Duration(_alt, 24).Unknown).ShouldEqual((1, 2));

    [Fact] void should_count_price_bands_using_per_unit_buyout_and_inclusive_tolerance() =>
        (Sold(ListingAskBand.Below), Sold(ListingAskBand.At), Sold(ListingAskBand.Above)).ShouldEqual((1, 2, 1));

    [Fact] void should_group_posts_without_a_market_observation() =>
        (_rows.Single(row => row.CharacterId == _owner && row.AskBand == ListingAskBand.NoMarket).Unknown).ShouldEqual(1);

    [Fact] void should_suppress_rates_with_too_few_settled_listings() => Duration(_owner, 48).SellThrough.ShouldBeNull();

    [Fact] void should_divide_sales_by_settled_listings_when_the_minimum_is_met() => Duration(_owner, 24).SellThrough.ShouldEqual(0.8m);

    ListingReviewRow Duration(CharacterId character, int hours) => _rows.Single(row => row.CharacterId == character && row.DurationHours == hours);

    int Sold(ListingAskBand band) => _rows.Single(row => row.CharacterId == _owner && row.AskBand == band).Sold;

    ListingOutcomeMath.Posting Post(long buyout, long? market, int hour, int duration = 24, int quantity = 10) => new(_owner, new("Seller"), new()
    {
        ItemId = 1, Quantity = quantity, DurationHours = duration, PostedAt = _postedAt.AddHours(hour), BuyoutCopper = buyout, LowestAskCopper = market
    });
}
