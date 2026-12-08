using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Restock.Substitutions.Saving.Demo;

/// <summary>The demo's sample group of interchangeable recovery consumables.</summary>
public sealed class ConsumableGroupDemoSeed : IDemoSeed
{
    public int Position => 130;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(context.Workspace, new ConsumableGroupSaved(context.Workspace,
            new(new(context.IdFor("consumable-group", "sample-recovery-supplies")), "Sample recovery supplies", [DemoObservations.HealingDraught, DemoObservations.HealingTonic])));
    }
}
