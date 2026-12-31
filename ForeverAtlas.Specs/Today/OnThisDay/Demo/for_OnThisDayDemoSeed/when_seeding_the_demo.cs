using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Today.OnThisDay;
using ForeverAtlas.Today.OnThisDay.Demo;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Time.Testing;
using Memories = ForeverAtlas.Today.OnThisDay.OnThisDay;

namespace ForeverAtlas.Specs.Today.OnThisDay.Demo.for_OnThisDayDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    [Theory]
    [InlineData(4, new[] { 12, 1 })]
    [InlineData(31, new[] { 12 })]
    public async Task should_show_the_available_zone_anniversaries(int day, int[] months)
    {
        using var scenario = new EventScenario();
        var now = new DateTimeOffset(2025, 12, day, 12, 0, 0, TimeSpan.Zero);
        var sample = DemoAccountFixture.Build(now, includeWorkspaceSamples: true);
        var seedContext = DemoSeedContext.For(workspace, now, sample, context.Commands);
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated("Demo workspace", true));
        var roster = ImportTranslation.Translate(workspace, sample, isDemo: true).Where(entry => entry.Event is CharacterObserved);
        foreach (var entry in roster.Concat(await new OnThisDayDemoSeed().Seed(seedContext)))
            await scenario.Given.ForEventSource(entry.EventSourceId).Events(entry.Event);

        var result = await Memories.AnniversariesForWorkspace(workspace, TimeZoneInfo.Utc.Id, scenario.ReadModels, new FakeTimeProvider(now))
            .FirstAsync().ToTask(TestContext.Current.CancellationToken);

        result.Entries.Where(entry => entry.Moment.Kind == OnThisDayKind.FirstZoneVisit && entry.Moment.CharacterName?.Value == "Demo Quill")
            .Select(entry => entry.Months).ShouldEqual(months);
    }
}
