using System.Text.Json;
using Cratis.Arc;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.PlayersMet.Forgetting;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Workspaces.PlayersMet.for_ForgetPlayersMet;

public class when_forgetting_one_player : Specification
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task should_only_forget_one_player_when_authorized_in_an_active_workspace(bool sameOrigin, bool retired)
    {
        using var history = new PrivateHistoryStore();
        await using var scenario = new CommandScenario<ForgetPlayersMet>();
        var now = new DateTimeOffset(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
        history.ConfigureCommands(scenario.Services, sameOrigin);
        var workspace = WorkspaceId.New();
        var optedIn = now.AddDays(-3);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false), new PlayersMetEnabled(optedIn));
        var first = new GroupEncounter("PlayerOne", "Realm", null, null, null, now.AddDays(-2).ToUnixTimeSeconds(), null);
        var latest = first with { JoinedAt = now.AddDays(-1).ToUnixTimeSeconds() };
        var unaffected = latest with { Realm = "AnotherRealm" };
        history.Store.Import(workspace.Value, [first, latest, unaffected], optedIn.ToUnixTimeSeconds(), now);
        var person = history.Store.Read(workspace.Value, PlayersMetStore.Cutoff(now), 0)
            .Single(row => row.Encounter == latest).Id;

        if (retired) scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        var command = JsonSerializer.Deserialize<ForgetPlayersMet>(
            $$"""{"workspaceId":"{{workspace.Value:D}}","person":{{person}}}""", new ArcOptions().JsonSerializerOptions)!;

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        var remaining = history.Store.Read(workspace.Value, PlayersMetStore.Cutoff(now), 0);
        if (!sameOrigin)
        {
            Assert.False(result.IsAuthorized);
            await scenario.ShouldNotHaveAppendedEvents();
            Assert.Equal(3, remaining.Length);
            return;
        }

        if (retired)
        {
            result.ShouldBeAuthorized();
            result.ShouldNotHaveExceptions();
            var refusal = result.ValidationResults.Single();
            refusal.Reason.ShouldEqual(ValidationResultReason.Rule);
            refusal.Members.ShouldBeEmpty();
            await scenario.ShouldNotHaveAppendedEvents();
            remaining.Length.ShouldEqual(3);
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ForgetPlayersMet, PlayersMetForgotten>(workspace, fact => fact.RemovedCount == 2);
        Assert.Equal(unaffected, Assert.Single(remaining).Encounter);
        var recorded = Assert.Single(await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace),
            entry => entry.Content is PlayersMetForgotten);
        Assert.DoesNotContain(recorded.Context.Causation, entry => entry.Properties.Keys.Any(key =>
            string.Equals(key, nameof(ForgetPlayersMet.Person), StringComparison.OrdinalIgnoreCase)));
    }
}
