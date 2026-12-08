using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Gear.GearSets.Importing.Demo;

/// <summary>The demo tailor's sample ItemRack gear set.</summary>
public sealed class GearSetsDemoSeed : IDemoSeed
{
    public int Position => 160;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>([new(context.Character(Aster), new GearSetsObserved(context.Workspace, GearSetAddon.ItemRack, context.Now.AddHours(-2),
            [new("Sample expedition set", [new(5, Vest), new(16, Wand), new(17, null)])]))]);
}
