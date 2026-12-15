using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Agenda.LentAndOwed;
using ForeverAtlas.Agenda.LentAndOwed.Closing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Agenda.LentAndOwed.Removing;
using ForeverAtlas.Agenda.LentAndOwed.Reopening;
using ForeverAtlas.Agenda.LentAndOwed.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Agenda.LentAndOwed.for_LentAndOwedBook;

public class when_changing_an_entry
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly LentAndOwedId _entry = new(Guid.NewGuid());
    static readonly LentAndOwedTerms Terms = new(LoanDirection.Lent, new("Quill"), LoanKind.Gold, new(300), null, null, null, null, null, null);
    static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task should_replace_the_intent_with_the_revised_terms()
    {
        await using var scenario = Scenario<ReviseLentAndOwed>();
        Seed(scenario);
        var terms = Terms with { Direction = LoanDirection.Borrowed, Copper = new(450), ReturnBy = new("2030-05-09") };

        var result = await scenario.Execute(new(_workspace, _entry, terms), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(new LentAndOwedRevised(_workspace, _entry, terms));
    }

    [Theory]
    [InlineData(LoanResolution.Returned)]
    [InlineData(LoanResolution.Forgiven)]
    [InlineData(LoanResolution.WrittenOff)]
    public async Task should_close_the_entry_with_the_chosen_resolution(LoanResolution resolution)
    {
        await using var scenario = Scenario<CloseLentAndOwed>();
        Seed(scenario);

        var result = await scenario.Execute(new(_workspace, _entry, resolution), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(new LentAndOwedClosed(_workspace, _entry, resolution));
    }

    [Fact]
    public async Task should_reopen_a_closed_entry()
    {
        await using var scenario = Scenario<ReopenLentAndOwed>();
        Seed(scenario, new LentAndOwedClosed(_workspace, _entry, LoanResolution.Returned));

        var result = await scenario.Execute(new(_workspace, _entry), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(new LentAndOwedReopened(_workspace, _entry));
    }

    [Fact]
    public async Task should_remove_an_entry()
    {
        await using var scenario = Scenario<RemoveLentAndOwed>();
        Seed(scenario);

        var result = await scenario.Execute(new(_workspace, _entry), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEventsInOrder(new LentAndOwedRemoved(_workspace, _entry));
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("removed")]
    [InlineData("another workspace")]
    public async Task should_not_close_an_entry_that_is_not_open_in_this_workspace(string state)
    {
        await using var scenario = Scenario<CloseLentAndOwed>();
        if (state == "closed") Seed(scenario, new LentAndOwedClosed(_workspace, _entry, LoanResolution.Returned));
        if (state == "removed") Seed(scenario, new LentAndOwedRemoved(_workspace, _entry));
        if (state == "another workspace")
        {
            var other = WorkspaceId.New();
            scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
            scenario.Given.ForEventSource(other).Events(new WorkspaceCreated(new("Other"), false), new LentAndOwedRecorded(other, _entry, Terms));
        }

        var result = await scenario.Execute(new(_workspace, _entry, LoanResolution.Returned), Token);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(CloseLentAndOwed.EntryId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_not_reopen_an_entry_that_is_already_open()
    {
        await using var scenario = Scenario<ReopenLentAndOwed>();
        Seed(scenario);

        var result = await scenario.Execute(new(_workspace, _entry), Token);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(ReopenLentAndOwed.EntryId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    static CommandScenario<T> Scenario<T>() where T : class
    {
        var scenario = new CommandScenario<T>();
        // Scenario events occur at the Chronicle testing clock's start (2026-01-01 UTC); decide a day later so closed entries are still retained.
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero)));
        return scenario;
    }

    void Seed<T>(CommandScenario<T> scenario, params object[] later) where T : class =>
        scenario.Given.ForEventSource(_workspace).Events([new WorkspaceCreated(new("Home"), false), new LentAndOwedRecorded(_workspace, _entry, Terms), .. later]);
}
