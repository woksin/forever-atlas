using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Farming.Sessions.Sampling.Demo;

/// <summary>The demo's sample farm sessions, logged for the courier.</summary>
public sealed class SampleFarmSessionsDemoSeed : IDemoSeed
{
    public int Position => 540;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult(SampleFarmSessions.Build(context.Workspace, context.Character(Ember), context.Export.ExportedAt));
}
