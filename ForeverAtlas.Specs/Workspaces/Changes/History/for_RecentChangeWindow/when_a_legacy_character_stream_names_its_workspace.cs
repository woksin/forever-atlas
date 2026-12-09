using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.History;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_RecentChangeWindow;

public class when_a_legacy_character_stream_names_its_workspace
{
    [Fact]
    public async Task should_list_gear_and_reputation_goals_for_the_named_workspace_instead_of_the_index()
    {
        await using var scenario = new QueryScenario<RecentChangeRow>();
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.UnixEpoch));
        scenario.Services.AddHttpContextAccessor();
        scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(new KnownInstancesOf<IRecentChangeSource>(
            [new GearGoalChangeSource(), new ReputationGoalChangeSource()]));
        var workspace = WorkspaceId.New();
        var unindexed = CharacterId.New();
        var indexedButNamedElsewhere = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false),
            new WorkspaceImportIndexed(ImportBatchId.New(), [indexedButNamedElsewhere.Value]));
        // The goal events themselves never named a workspace, even when a later fact on their stream did.
        scenario.Given.ForEventSource(unindexed).Events(
            new GearUpgradeGoalSet(1, 5001, null), new ReputationGoalSet(9920001, ReputationStanding.Honored),
            new RosterPlanSet(workspace, new(["Alchemy"], [], [])));
        scenario.Given.ForEventSource(indexedButNamedElsewhere).Events(
            new GearUpgradeGoalSet(1, 5001, null), new ReputationGoalSet(9920001, ReputationStanding.Honored),
            new RosterPlanSet(WorkspaceId.New(), new(["Alchemy"], [], [])));

        var result = await scenario.Perform(nameof(RecentChangeRow.RecentChangesInWorkspace),
            new QueryArguments { ["workspaceId"] = workspace.Value }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        var rows = Assert.IsAssignableFrom<IEnumerable<RecentChangeRow>>(result.Data).ToArray();
        Assert.All(rows, row => Assert.Equal<Guid?>(unindexed.Value, row.StreamId));
        Assert.Equal([RecentChangeKind.ReputationGoalChanged, RecentChangeKind.GearGoalChanged], rows.Select(row => row.Kind).Order());
    }
}
