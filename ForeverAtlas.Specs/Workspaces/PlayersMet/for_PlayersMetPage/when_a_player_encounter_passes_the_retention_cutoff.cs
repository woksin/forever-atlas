using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Workspaces.PlayersMet.for_PlayersMetPage;

public class when_a_player_encounter_passes_the_retention_cutoff : Specification
{
    [Fact]
    public async Task should_hide_expired_encounters_without_deleting_them_or_appending_events()
    {
        using var history = new PrivateHistoryStore();
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var capturedAt = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var optedIn = capturedAt.AddDays(-2);
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false), new PlayersMetEnabled(optedIn));
        var models = new InMemoryReadModels();
        models.SetInstance<WorkspaceContents>(workspace.Value, new(workspace, false, [], [], PlayersMet: new(true, optedIn)));
        var expired = new GroupEncounter("PlayerOne", "Realm", null, null, null, capturedAt.AddDays(-1).ToUnixTimeSeconds(), null);
        var current = expired with { JoinedAt = capturedAt.ToUnixTimeSeconds() };
        history.Store.Import(workspace.Value, [expired, current], optedIn.ToUnixTimeSeconds(), capturedAt);

        // The current encounter is exactly at the inclusive cutoff; older rows belong to the cleanup job.
        var page = await PlayersMetPage.ForWorkspace(workspace.Value, history.Store, models,
            new FakeTimeProvider(capturedAt.AddDays(30)), TestContext.Current.CancellationToken);

        Assert.True(page.Enabled);
        Assert.Equal(current, Assert.Single(page.Rows).Encounter);
        Assert.Contains(history.Store.Read(workspace.Value, 0, 0), row => row.Encounter == expired);
        await scenario.EventLog.ShouldHaveTailSequenceNumber(1);
    }
}
