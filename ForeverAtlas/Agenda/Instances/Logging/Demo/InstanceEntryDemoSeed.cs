using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Agenda.Instances.Logging.Demo;

/// <summary>The demo's three recent instance entries for the tailor.</summary>
public sealed class InstanceEntryDemoSeed : IDemoSeed
{
    public int Position => 231;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        var tracker = InstanceTrackerId.For(context.Workspace);
        foreach (var minutesAgo in new[] { 32, 19, 6 })
        {
            yield return new(tracker, new InstanceEntryLogged(context.Workspace, tailor, "Fixture Sunken Hall", context.Now.AddMinutes(-minutesAgo)));
        }
    }
}
