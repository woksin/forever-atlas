using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Abandoning;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Today.Challenges.for_AbandonWeeklyChallenge;

public class when_abandoning_a_challenge : Specification
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task should_append_only_for_an_accepted_challenge_in_this_workspace(bool known, bool owned)
    {
        await using var scenario = new CommandScenario<AbandonWeeklyChallenge>();
        var workspace = WorkspaceId.New();
        var now = new DateTimeOffset(2026, 3, 4, 12, 0, 0, TimeSpan.Zero);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Test"), false));
        var id = new ChallengeId(Guid.NewGuid());
        if (known)
        {
            var owner = owned ? workspace : WorkspaceId.New();
            scenario.Given.ForEventSource(owner).Events(new WeeklyChallengeAccepted(owner, id, new("2026-03-02"), new(ChallengeKind.Goals), 1, null, null));
        }

        var result = await scenario.Execute(new(workspace, id), TestContext.Current.CancellationToken);

        if (owned)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<AbandonWeeklyChallenge, WeeklyChallengeAbandoned>(workspace,
                fact => fact.WorkspaceId == workspace && fact.ChallengeId == id && fact.At == now);
        }
        else
        {
            result.ShouldBeRejected();
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
