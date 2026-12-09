using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Market.Deals.Excluding;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Market.Deals.Excluding.for_SetDealItemExclusion;

public class when_another_exclusion_takes_the_last_slot_before_commit : Specification
{
    readonly CommandScenario<SetDealItemExclusion> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var preferences = DealPreferencesId.For(_workspace);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.Given.ForEventSource(preferences).Events(Enumerable.Range(1, DealPreferences.MaximumExcludedItems - 1)
            .Select(item => new DealItemExclusionChanged(item, true)).ToArray());
        _scenario.AppendConcurrently(preferences, new DealItemExclusionChanged(DealPreferences.MaximumExcludedItems, true));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, DealPreferences.MaximumExcludedItems + 1, true));

    [Fact]
    public void should_conflict_at_the_capacity_boundary() => _result.ValidationResults.ShouldContain(result =>
        result.Reason == ValidationResultReason.ConcurrencyViolation && result.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_an_exclusion() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
