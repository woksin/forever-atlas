using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.for_DemoCurrencySeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoCurrencySeed().Seed(context)];

    [Fact] public void should_sit_between_the_inventory_seeds_and_the_auction_history() =>
        new DemoCurrencySeed().Position.ShouldEqual(500);

    [Fact] public void should_record_one_reading_per_character_for_each_of_three_days() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Reading(entry).ObservedAt:o}|{Reading(entry).Copper!.Value}")
            .ShouldEqual(new[]
            {
                $"{context.Character(DemoAccountFixture.Aster)}|{anchor.AddDays(-18):o}|895500",
                $"{context.Character(DemoAccountFixture.Ember)}|{anchor.AddDays(-18):o}|30050",
                $"{context.Character(DemoAccountFixture.Aster)}|{anchor.AddDays(-10):o}|1110600",
                $"{context.Character(DemoAccountFixture.Ember)}|{anchor.AddDays(-10):o}|17250",
                $"{context.Character(DemoAccountFixture.Aster)}|{anchor.AddDays(-3):o}|1216000",
                $"{context.Character(DemoAccountFixture.Ember)}|{anchor.AddDays(-3):o}|12000"
            });

    [Fact] public void should_complete_each_reading_on_the_demo_import_and_source() =>
        _events.Select(Reading).All(fact =>
            fact.ImportBatchId == context.Batch && fact.Completeness == SectionCompleteness.Complete && fact.Source == export.Source.Id.Value)
            .ShouldBeTrue();

    static CurrencyObserved Reading(EventForEventSourceId entry) => (CurrencyObserved)entry.Event;
}
