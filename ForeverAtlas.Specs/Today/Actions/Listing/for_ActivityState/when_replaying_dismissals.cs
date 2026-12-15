using System.Text.Json;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Today.Actions;
using ForeverAtlas.Today.Actions.Dismissing;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Actions.Restoring;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Today.Actions.Listing.for_ActivityState;

public class when_replaying_dismissals : Specification
{
    const string LegacyKey = "legacy";
    const string ActiveKey = "active";
    const string RestoredKey = "restored";
    const string SuggestionTitle = "Fixture";

    readonly ReadModelScenario<ActivityState> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();

    void Because()
    {
        var legacyPayload = JsonSerializer.Serialize(new { WorkspaceId = _workspace, ActivityKey = LegacyKey });
        var legacyDismissal = JsonSerializer.Deserialize<ActivityDismissed>(legacyPayload)!;
        _scenario.CollectEventsFor(ActivityStateId.For(_workspace, LegacyKey), [legacyDismissal]);
        _scenario.CollectEventsFor(ActivityStateId.For(_workspace, ActiveKey), [Dismiss(ActiveKey)]);
        _scenario.CollectEventsFor(ActivityStateId.For(_workspace, RestoredKey), [
            Dismiss(RestoredKey),
            new ActivityRestored(_workspace, RestoredKey)
        ]);
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_list_the_dismissed_suggestion_with_its_reason() =>
        Dismissal(ActiveKey).ShouldEqual((true, (ActivityDismissalReason?)ActivityDismissalReason.TooFar, SuggestionTitle));

    [Fact]
    public void should_list_a_legacy_dismissal_without_a_reason() => Dismissal(LegacyKey).ShouldEqual((true, null, null));

    [Fact]
    public void should_clear_the_dismissal_and_reason_on_undo() => Dismissal(RestoredKey).ShouldEqual((false, null, null));

    ActivityDismissed Dismiss(string key) => new DismissActivity(_workspace, new ActivityKey(key), ActivityDismissalReason.TooFar, SuggestionTitle).Handle();

    (bool IsDismissed, ActivityDismissalReason? Reason, string? Title) Dismissal(string key)
    {
        var state = _scenario.InstanceForEventSourceId(ActivityStateId.For(_workspace, key))!;
        return (state.IsDismissed, state.DismissalReason, state.DismissedSuggestionTitle);
    }
}
