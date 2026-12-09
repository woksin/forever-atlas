using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Cooldowns.Record;
using ForeverAtlas.Professions.Cooldowns.Record.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Professions.Cooldowns.Record.Demo.for_CooldownDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new CooldownDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_currency_readings() =>
        new CooldownDemoSeed().Position.ShouldEqual(510);

    [Fact] public void should_record_one_transmute_cooldown_on_the_tailor_ready_thirty_minutes_before_the_anchor() =>
        _events.Select(entry => $"{entry.EventSourceId}|{Cooldown(entry).CooldownGroup}|{Cooldown(entry).ReadyAt:o}").ShouldEqual(new[]
        {
            $"{context.Character(DemoAccountFixture.Aster)}|{TransmuteCooldown}|{anchor.AddMinutes(-30):o}"
        });

    static ProfessionCooldownRecorded Cooldown(EventForEventSourceId entry) => (ProfessionCooldownRecorded)entry.Event;
}
