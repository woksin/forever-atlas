using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.given;

/// <summary>Seeds with fixed positions, each contributing events that are distinct from every other seed's.</summary>
public class a_fixed_set_of_seeds : a_demo_seed_context
{
    protected static EventForEventSourceId[] EventsOf(int count) =>
        [.. Enumerable.Range(0, count).Select(_ => new EventForEventSourceId(WorkspaceId.New(), new WorkspaceImportIndexed(ImportBatchId.New(), [])))];

    protected sealed class PositionedSeed(int position, EventForEventSourceId[] events) : IDemoSeed
    {
        public int Position => position;

        public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
            Task.FromResult<IEnumerable<EventForEventSourceId>>(events);
    }

    protected sealed class OtherPositionedSeed(int position) : IDemoSeed
    {
        public int Position => position;

        public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
            Task.FromResult<IEnumerable<EventForEventSourceId>>([]);
    }
}
