using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.StartingFromRun;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

public class when_listing_runs : Specification
{
    [Fact]
    public async Task should_show_the_ten_latest_left_runs_with_the_total_and_mark_the_used_one()
    {
        var scenario = new RunSplitScenario([
            RunSplitScenario.Run("open", enteredMinutesAgo: 1, left: false),
            .. Enumerable.Range(1, 11).Select(number => RunSplitScenario.Run($"run-{number}", enteredMinutesAgo: number + 1))]);
        var used = GroupSplitId.ForRun(scenario.WorkspaceId, "run-2");
        scenario.Models.SetInstance<WorkspaceContents>(scenario.WorkspaceId.Value, scenario.Workspace with { GroupSplitIds = [used] });

        var listed = await SplitRuns.RunsForSplits(scenario.WorkspaceId, scenario.Models, CancellationToken.None);

        listed.LeftCount.ShouldEqual(11);
        listed.Runs.Select(run => run.RunId).ShouldEqual(Enumerable.Range(1, 10).Select(number => $"run-{number}"));
        listed.Runs.Single(run => run.SplitId is not null).SplitId.ShouldEqual(used);
    }
}
