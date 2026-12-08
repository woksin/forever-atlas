using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Agenda.Instances.Capping.Demo;

/// <summary>The demo's hourly instance-entry cap.</summary>
public sealed class InstanceCapDemoSeed : IDemoSeed
{
    public int Position => 230;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(InstanceTrackerId.For(context.Workspace), new InstanceEntryCapSet(context.Workspace, 3));
    }
}
