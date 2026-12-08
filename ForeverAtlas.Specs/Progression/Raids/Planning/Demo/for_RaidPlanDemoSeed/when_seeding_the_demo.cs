using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Progression.Raids.Planning.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Raids.Planning.Demo.for_RaidPlanDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RaidPlanDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_timer_seed() => new RaidPlanDemoSeed().Position.ShouldEqual(220);

    [Fact] public void should_plan_the_fixture_vault_for_the_tailor_and_the_courier() =>
        Describe(_events.Single()).ShouldEqual(
            $"{workspace}|fx-vault|Fixture Vault|{anchor.AddDays(2):o}|UTC|{context.Character(DemoAccountFixture.Aster)},{context.Character(DemoAccountFixture.Ember)}|{FixtureCatalog.Build}|{FixtureCatalog.Version.Version}");

    [Fact] public void should_derive_the_plan_id_from_the_workspace() =>
        _events.Single().EventSourceId.ToString().ShouldEqual(new RaidPlanId(context.IdFor("raid-plan", "fixture-vault")).ToString());

    static string Describe(EventForEventSourceId entry)
    {
        var fact = (RaidPlanCreated)entry.Event;
        return $"{fact.WorkspaceId}|{fact.Content}|{fact.ContentName}|{fact.PlannedAt:o}|{fact.TimeZoneId}|{string.Join(',', fact.Characters)}|{fact.GameBuild}|{fact.CatalogVersion}";
    }
}
