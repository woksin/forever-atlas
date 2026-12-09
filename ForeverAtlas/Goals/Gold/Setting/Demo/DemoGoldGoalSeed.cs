using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Goals.Gold.Setting.Demo;

/// <summary>The demo's sample gold goal.</summary>
public sealed class DemoGoldGoalSeed : IDemoSeed
{
    public int Position => 240;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>(
            [new(context.Workspace, new GoldGoalSet(context.IdFor("gold-goal", "sample-expedition-fund"), "Sample expedition fund", 1_500_000, null, context.Now.AddDays(18), 7, 30))]);
}
