using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Groups.NightPicker;
using ForeverAtlas.Groups.NightPicker.Proposing;
using ForeverAtlas.Groups.NightPicker.Removing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.NightPicker.for_RemoveRaidNightPoll;

public class when_the_workspace_is_full : Specification
{
    static readonly DateOnly[] _dates = [new(2027, 1, 8), new(2027, 1, 9)];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_make_room_only_once_a_poll_is_removed(bool removed)
    {
        await using var scenario = new CommandScenario<ProposeRaidNights>();
        var workspace = WorkspaceId.New();
        var polls = Enumerable.Range(0, 50).Select(_ => new RaidNightPollId(Guid.NewGuid())).ToArray();
        var events = polls.Select(object (poll) => new RaidNightsProposed(workspace, poll, _dates)).Prepend(new WorkspaceCreated(new("Home"), false));
        if (removed) events = events.Append(new RaidNightPollRemoved(workspace, polls[0]));
        scenario.Given.ForEventSource(workspace).Events([.. events]);

        var result = await scenario.Execute(new(workspace, new(Guid.NewGuid()), _dates), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldEqual(removed);
    }

    [Fact]
    public async Task should_not_bring_back_a_removed_poll_when_its_proposal_is_repeated()
    {
        await using var scenario = new CommandScenario<ProposeRaidNights>();
        var workspace = WorkspaceId.New();
        var poll = new RaidNightPollId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
            new RaidNightsProposed(workspace, poll, _dates), new RaidNightPollRemoved(workspace, poll));

        var result = await scenario.Execute(new(workspace, poll, _dates), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
    }
}
