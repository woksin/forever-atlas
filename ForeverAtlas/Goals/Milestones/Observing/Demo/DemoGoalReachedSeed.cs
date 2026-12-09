using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Goals.Milestones.Observing.Demo;

/// <summary>The demo's reached level goal.</summary>
public sealed class DemoGoalReachedSeed : IDemoSeed
{
    public int Position => 310;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>(
            [new(context.Workspace, new GoalReachedObserved(GoalKind.Account, context.IdFor("goal", "level")))]);
}
