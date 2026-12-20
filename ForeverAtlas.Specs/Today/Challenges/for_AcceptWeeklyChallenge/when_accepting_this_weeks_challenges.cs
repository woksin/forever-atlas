using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Abandoning;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Today.Challenges.for_AcceptWeeklyChallenge;

public class when_accepting_this_weeks_challenges : Specification
{
    static readonly DateTimeOffset _now = new(2026, 3, 4, 12, 0, 0, TimeSpan.Zero);
    static readonly ReviewWeekStart _week = new("2026-03-02");
    readonly WorkspaceId _workspace = WorkspaceId.New();

    [Theory]
    [InlineData(3, ChallengeKind.Auctions, "2026-03-02")]
    [InlineData(1, ChallengeKind.Goals, "2026-03-02")]
    [InlineData(0, ChallengeKind.Goals, "2026-02-23")]
    [InlineData(0, ChallengeKind.Goals, "2026-03-09")]
    public async Task should_refuse_a_fourth_duplicate_or_out_of_week_choice(int accepted, string kind, string week)
    {
        await using var scenario = Scenario();
        var existing = new[] { ChallengeKind.Goals, ChallengeKind.PlayDays, ChallengeKind.FarmRate }.Take(accepted).Select(Accepted).ToArray();
        if (existing.Length != 0) scenario.Given.ForEventSource(_workspace).Events(existing);

        var result = await scenario.Execute(new(_workspace, new(week), "UTC", new(kind), 1, null, null), TestContext.Current.CancellationToken);

        result.ShouldBeRejected();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_allow_the_kind_again_after_an_abandonment()
    {
        await using var scenario = Scenario();
        var first = Accepted(ChallengeKind.Goals);
        scenario.Given.ForEventSource(_workspace).Events(first, new WeeklyChallengeAbandoned(_workspace, first.ChallengeId, _now));

        var result = await scenario.Execute(new(_workspace, _week, "UTC", first.Kind, 2, null, null), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<AcceptWeeklyChallenge, WeeklyChallengeAccepted>(_workspace, fact =>
            fact.ChallengeId != first.ChallengeId && fact.WorkspaceId == _workspace && fact.WeekStart == _week && fact.Kind == first.Kind && fact.Target == 2);
    }

    [Fact]
    public async Task should_refuse_an_acceptance_if_another_acceptance_fills_the_last_slot_before_commit()
    {
        await using var scenario = Scenario();
        scenario.Given.ForEventSource(_workspace).Events(Accepted(ChallengeKind.Goals), Accepted(ChallengeKind.FarmRate));
        scenario.AppendConcurrently(_workspace, Accepted(ChallengeKind.PlayDays));

        var result = await scenario.Execute(new(_workspace, _week, "UTC", new(ChallengeKind.Auctions), 1, null, null), TestContext.Current.CancellationToken);

        result.ValidationResults.ShouldContain(error => error.Reason == ValidationResultReason.ConcurrencyViolation);
        await scenario.ShouldNotHaveAppendedEvents();
    }

    CommandScenario<AcceptWeeklyChallenge> Scenario()
    {
        var scenario = new CommandScenario<AcceptWeeklyChallenge>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = "On" }).Build());
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Test"), false));
        return scenario;
    }

    WeeklyChallengeAccepted Accepted(string kind) => new(_workspace, new(Guid.NewGuid()), _week, new(kind), 1, null,
        kind == ChallengeKind.FarmRate ? "Felwood" : null);
}
