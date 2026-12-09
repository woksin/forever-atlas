using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Gear.GoalSetting.Demo;

/// <summary>The demo tailor's sample gear upgrade goal.</summary>
public sealed class GearUpgradeGoalDemoSeed : IDemoSeed
{
    public int Position => 270;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>([new(context.Character(Aster), new GearUpgradeGoalSet(1, 9900001, "recipe:9900001"))]);
}
