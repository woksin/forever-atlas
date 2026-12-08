using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.for_DemoAuctionHistorySeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoAuctionHistorySeed().Seed(context)];

    [Fact] public void should_follow_the_currency_seed() => new DemoAuctionHistorySeed().Position.ShouldEqual(600);

    [Fact] public void should_record_both_older_listing_snapshots_for_the_tailor_in_order() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Listing(entry).ObservedAt:o}|{Listing(entry).Listings.Single().AuctionId}|{Listing(entry).Listings.Single().BuyoutCopper}")
            .ShouldEqual(new[]
            {
                $"{context.Character(DemoAccountFixture.Aster)}|{anchor.AddDays(-6):o}|9952013|100",
                $"{context.Character(DemoAccountFixture.Aster)}|{anchor.AddDays(-1).AddHours(-1):o}|9952014|150"
            });

    [Fact] public void should_record_them_as_partial_on_the_demo_import_and_source() =>
        _events.Select(Listing).All(fact =>
            fact.ImportBatchId == context.Batch && fact.Completeness == SectionCompleteness.Partial && fact.Source == export.Source.Id.Value)
            .ShouldBeTrue();

    static AuctionListingsObserved Listing(EventForEventSourceId entry) => (AuctionListingsObserved)entry.Event;
}
