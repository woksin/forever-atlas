using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Collections.Goals.Setting.Demo;

/// <summary>The demo's sample mount and pet collection goals.</summary>
public sealed class DemoCollectionGoalSeed : IDemoSeed
{
    public int Position => 250;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>(
        [
            new(context.Workspace, new CollectionGoalSet(CollectionKind.Mount, 990001, 25, null)), // Sample glider: acquired.
            new(context.Workspace, new CollectionGoalSet(CollectionKind.Pet, 990002, 20, null)) // Sample moth: not observed.
        ]);
}
