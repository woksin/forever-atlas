using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Instances.Recaps.Demo;
using ForeverAtlas.Progression.Instances.Splits;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Progression.Instances.Recaps.Demo.for_InstanceRecapsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    readonly EventScenario _scenario = new();
    DungeonSplitGroup _hall = null!;
    DungeonSplitGroup _deeps = null!;

    async Task Because()
    {
        await _scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated("Demo workspace", true),
            WorkspaceImportIndexed.For(workspace, export).Event);
        var roster = ImportTranslation.Translate(workspace, export, isDemo: true).Where(entry => entry.Event is CharacterObserved);
        foreach (var entry in roster.Concat(await new InstanceRecapsDemoSeed().Seed(context)))
            await _scenario.Given.ForEventSource(entry.EventSourceId).Events(entry.Event);

        var groups = (await DungeonSplitGroup.DungeonSplitsInWorkspace(workspace, _scenario.ReadModels)
            .FirstAsync().ToTask(TestContext.Current.CancellationToken)).ToDictionary(group => group.Name!);
        _hall = groups["Fixture Sunken Hall"];
        _deeps = groups["Blackfathom Deeps"];
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_compare_three_timed_runs_across_characters_and_keep_the_incomplete_run() =>
        _hall.Runs.Select(run => (run.CharacterName.Value, run.DeltaSeconds, run.ObservedDeaths)).ShouldEqual(
            [("Demo Aster", 0d, null), ("Demo Ember", 360d, null), ("Demo Aster", 780d, 1), ("Demo Aster", null, null)]);

    [Fact]
    public void should_show_a_median_above_the_best_and_boss_deltas_for_a_slower_run() =>
        (_hall.BestClearSeconds, _hall.MedianClearSeconds, _hall.Runs[1].BossSplits.Last().DeltaSeconds)
            .ShouldEqual(((double?)2280, (double?)2640, (double?)180));

    [Fact]
    public void should_compare_the_second_dungeon_without_inventing_boss_splits() =>
        _deeps.Runs.Select(run => (run.ClearSeconds, run.BossSplits.Count)).ShouldEqual([(2040d, 0), (2460d, 0)]);
}
