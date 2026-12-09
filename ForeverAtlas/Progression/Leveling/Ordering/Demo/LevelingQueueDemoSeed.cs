using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Leveling.Ordering.Demo;

/// <summary>The demo's leveling queue: the courier, the scribe, then the tailor.</summary>
public sealed class LevelingQueueDemoSeed : IDemoSeed
{
    public int Position => 1000;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>([new(context.Workspace,
            new LevelingQueueOrderSet([context.Character(Ember), context.Character("demo-quill"), context.Character(Aster)]))]);
}
