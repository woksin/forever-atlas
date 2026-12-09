using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Professions.Cooldowns.Record.Demo;

/// <summary>The demo's transmute cooldown for the tailor.</summary>
public sealed class CooldownDemoSeed : IDemoSeed
{
    public int Position => 510;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var now = context.Export.ExportedAt;
        yield return new(context.Character(Aster), new ProfessionCooldownRecorded(TransmuteCooldown, now.AddMinutes(-30)));
    }
}
