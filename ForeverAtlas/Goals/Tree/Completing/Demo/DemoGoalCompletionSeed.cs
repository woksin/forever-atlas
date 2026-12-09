using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Goals.Tree.Completing.Demo;

/// <summary>The demo's completed field-map goal.</summary>
public sealed class DemoGoalCompletionSeed : IDemoSeed
{
    public int Position => 320;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context)
    {
        AccountGoalId fieldMap = context.IdFor("goal", "field-map");
        return Task.FromResult<IEnumerable<EventForEventSourceId>>([new(context.Workspace, new AccountGoalCompletionMarked(fieldMap, true))]);
    }
}
