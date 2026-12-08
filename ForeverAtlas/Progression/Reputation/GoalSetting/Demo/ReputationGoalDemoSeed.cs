using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Reputation.GoalSetting.Demo;

/// <summary>The demo tailor's sample reputation goal.</summary>
public sealed class ReputationGoalDemoSeed : IDemoSeed
{
    public int Position => 260;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>([new(context.Character(Aster), new ReputationGoalSet(9920001, ReputationStanding.Honored))]);
}
