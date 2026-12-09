using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Professions.Specializations.Demo;

/// <summary>The demo's fictional known recipe and difficulty bands for the tailor.</summary>
public sealed class SpecializationsDemoSeed : IDemoSeed
{
    public int Position => 150;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult(DemoSpecializations.Events(context.Workspace, context.Character(Aster), context.Batch, context.Now.AddHours(-2)));
}
