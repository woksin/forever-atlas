using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Today.Actions;
using ForeverAtlas.Today.Actions.Dismissing;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Actions.Restoring;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.Actions.Listing.for_ActivityState;

public class when_replaying_dismissals
{
    const string SuggestionTitle = "Fixture";
    static readonly DateTimeOffset Now = new(2026, 1, 11, 0, 0, 0, TimeSpan.Zero);

    readonly WorkspaceId _workspace = WorkspaceId.New();

    [Fact]
    public async Task should_list_the_dismissed_suggestion_with_its_reason() =>
        Assert.Equal((true, (ActivityDismissalReason?)ActivityDismissalReason.TooFar, (string?)SuggestionTitle), await Replay("active", Dismiss("active")));

    [Fact]
    public async Task should_list_a_legacy_dismissal_without_a_reason()
    {
        var legacy = JsonSerializer.Deserialize<ActivityDismissed>(JsonSerializer.Serialize(new { WorkspaceId = _workspace, ActivityKey = "legacy" }))!;
        Assert.Equal((true, (ActivityDismissalReason?)null, (string?)null), await Replay("legacy", legacy));
    }

    [Fact]
    public async Task should_clear_the_dismissal_and_reason_on_undo() =>
        Assert.Equal((false, (ActivityDismissalReason?)null, (string?)null), await Replay("restored", Dismiss("restored"), new ActivityRestored(_workspace, "restored")));

    ActivityDismissed Dismiss(string key) => new DismissActivity(_workspace, new ActivityKey(key), ActivityDismissalReason.TooFar, SuggestionTitle).Handle();

    async Task<(bool IsDismissed, ActivityDismissalReason? Reason, string? Title)> Replay(string key, params object[] facts)
    {
        using var scenario = new ReadModelScenario<ActivityState>();
        var source = ActivityStateId.For(_workspace, key);
        await scenario.ProcessAppendedEvents([.. facts.Select((fact, index) => new AppendedEvent(EventContext.EmptyWithEventSourceId(source) with
        {
            EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()), SequenceNumber = (ulong)index, Occurred = Now
        }, fact))]);
        var state = scenario.InstanceForEventSourceId(source)!;
        return (state.IsDismissed, state.DismissalReason, state.DismissedSuggestionTitle);
    }
}
