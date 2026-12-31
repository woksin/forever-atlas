using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Instances.Recaps.Demo;

public sealed class InstanceRecapsDemoSeed : IDemoSeed
{
    // These encounter IDs are reserved for this demo fixture; they are not game IDs.
    const int HallSteward = 2_147_000_001;
    const int TideScribe = 2_147_000_002;
    const int DrownedWarden = 2_147_000_003;

    const string BlackfathomDeeps = "Blackfathom Deeps";

    public int Position => 232;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context)
    {
        var now = context.Now;
        var aster = context.Character(Aster);
        var ember = context.Character(Ember);
        var olderHall = HallRun("sample-hall-1", now.AddDays(-18), 51, 12, 29, 49);
        return Task.FromResult<IEnumerable<EventForEventSourceId>>(
        [
            new(aster, new InstanceRecapsObserved(context.Batch, new(1, now,
            [
                new("sample-hall-4", DemoObservations.Instance, now.AddDays(-4), null, null, [], []),
                HallRun("sample-hall-2", now.AddDays(-11), 38, 9, 22, 36),
                Clear("sample-deeps-1", BlackfathomDeeps, now.AddDays(-14), 34, []),
                olderHall
            ]))),
            new(ember, new InstanceRecapsObserved(context.Batch, new(1, now,
            [
                HallRun("sample-hall-3", now.AddDays(-1), 44, 10, 25, 42),
                Clear("sample-deeps-2", BlackfathomDeeps, now.AddDays(-3), 41, [])
            ]))),
            new(aster, new DeathsObserved(context.Workspace, context.Batch, now,
                [new("sample-hall-death", olderHall.EnteredAt.AddMinutes(18))]))
        ]);
    }

    static InstanceRecap HallRun(string id, DateTimeOffset entry, int clear, int steward, int scribe, int warden) =>
        Clear(id, DemoObservations.Instance, entry, clear,
        [
            .. Encounter(HallSteward, "Fixture Hall Steward", entry.AddMinutes(steward), 1),
            .. Encounter(TideScribe, "Fixture Tide Scribe", entry.AddMinutes(scribe), 2),
            .. Encounter(DrownedWarden, "Fixture Drowned Warden", entry.AddMinutes(warden), 3)
        ]);

    static InstanceRecap Clear(string id, string name, DateTimeOffset entry, int minutes, RunEncounterObservation[] encounters) =>
        new(id, name, entry, entry.AddMinutes(minutes), null, [], encounters);

    static RunEncounterObservation[] Encounter(int id, string name, DateTimeOffset end, int minutes) =>
        [new(id, name, "start", end.AddMinutes(-minutes)), new(id, name, "end", end)];
}
