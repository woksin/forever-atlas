using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Timing;
using TimingResult = ForeverAtlas.Market.Selling.Timing.SaleTiming;

namespace ForeverAtlas.Specs.Market.Selling.Timing.for_SaleTiming;

public class when_bucketing_observed_mail : Specification
{
    TimingResult _timing = null!;

    void Because()
    {
        var character = CharacterId.New();
        var saturday = new DateTimeOffset(2026, 3, 28, 23, 30, 0, TimeSpan.Zero);
        _timing = SaleTimingBuckets.Bucketize([
            new(character, AuctionMailKind.Sale, null, null, saturday, false),
            new(character, AuctionMailKind.Expired, null, null, saturday.AddMinutes(60), false),
            new(character, AuctionMailKind.Sale, null, null, saturday.AddMinutes(120), false),
            new(character, AuctionMailKind.Cancelled, null, null, saturday.AddHours(4), false),
        ], TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo"));
    }

    [Fact]
    public void should_count_sales_and_expiries_on_the_local_weekday_without_filling_the_skipped_dst_hour() =>
        _timing.Buckets.Where(bucket => bucket.Sales > 0 || bucket.Expiries > 0)
            .ShouldEqual([new(6, 0, 1, 0), new(6, 1, 0, 1), new(6, 3, 1, 0)]);
}
