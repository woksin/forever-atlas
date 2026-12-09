using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>The demo's historical currency readings for the tailor and the courier.</summary>
public sealed class DemoCurrencySeed : IDemoSeed
{
    public int Position => 500;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var export = context.Export;
        var now = export.ExportedAt;
        var tailor = context.Character(Aster);
        var courier = context.Character(Ember);
        foreach (var (days, tailorCopper, courierCopper) in new (int, long, long)[]
        {
            (18, 895_500, 30_050), (10, 1_110_600, 17_250), (3, 1_216_000, 12_000)
        })
        {
            var at = now.AddDays(-days);
            // Historical readings on the same demo import; the latest observations remain unchanged.
            yield return new(tailor, new CurrencyObserved(context.Batch, SectionCompleteness.Complete, at, new Copper(tailorCopper), Source: export.Source.Id.Value));
            yield return new(courier, new CurrencyObserved(context.Batch, SectionCompleteness.Complete, at, new Copper(courierCopper), Source: export.Source.Id.Value));
        }
    }
}
