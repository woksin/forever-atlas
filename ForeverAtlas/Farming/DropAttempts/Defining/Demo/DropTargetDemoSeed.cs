using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.DropAttempts.Defining.Demo;

/// <summary>The demo's sample drop target.</summary>
public sealed class DropTargetDemoSeed : IDemoSeed
{
    public int Position => 530;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var now = context.Export.ExportedAt;
        yield return new(DropTargetId.New(), new DropTargetDefined(context.Workspace, 9952012, "Sample observatory lens",
            AttemptBasis.InstanceEntry, DemoObservations.Instance, "sample-sunken-hall-solo", null, null, now.AddDays(-7)));
    }
}
