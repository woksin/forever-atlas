using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Today.Overview;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Today.Overview.for_AccountSummary;

public class when_summarizing_workspace_observations : Specification
{
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly WorkspaceId _unobserved = WorkspaceId.New();
    readonly QueryScenario<AccountSummary> _scenario = new();
    AccountSummary _summary = null!;
    AccountSummary _withoutCompleteCurrency = null!;

    void Establish()
    {
        CharacterDirectoryEntry[] characters =
        [
            Character(_workspace, _now, SectionCompleteness.Complete, 125, SectionCompleteness.Complete),
            Character(_workspace, _now.AddDays(-7), SectionCompleteness.Complete, 0, SectionCompleteness.Unknown),
            Character(_workspace, _now.AddDays(-8), SectionCompleteness.Partial, 900, SectionCompleteness.Unknown),
            Character(_unobserved, _now, SectionCompleteness.Partial, null, SectionCompleteness.Unknown)
        ];
        foreach (var character in characters)
        {
            _scenario.Given.ForEventSource(character.Id.Value).ReadModel(character);
        }
        _scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
    }

    async Task Because()
    {
        _summary = await Summarize(_workspace);
        _withoutCompleteCurrency = await Summarize(_unobserved);
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_sum_only_complete_currency_in_the_workspace() => _summary.ObservedLiquidCopper.ShouldEqual(125L);

    [Fact]
    public void should_not_report_a_zero_total_when_no_currency_is_complete() => _withoutCompleteCurrency.ObservedLiquidCopper.ShouldBeNull();

    [Fact]
    public void should_mark_only_observations_older_than_seven_days_stale() => _summary.StaleCount.ShouldEqual(1);

    [Fact]
    public void should_treat_observed_zero_as_known_currency() => _summary.CharactersWithUnknownCurrency.ShouldEqual(1);

    async Task<AccountSummary> Summarize(WorkspaceId workspace) =>
        (AccountSummary)(await _scenario.Perform(nameof(AccountSummary.SummaryForWorkspace), new QueryArguments { ["workspaceId"] = workspace.Value })).Data;

    static CharacterDirectoryEntry Character(WorkspaceId workspace, DateTimeOffset at, SectionCompleteness completeness, long? copper, SectionCompleteness bank) =>
        new(new(Guid.NewGuid()), workspace, "Fixture Mage", null, null, null, null, GameRegion.Unknown, GameRuleset.Unknown, at, false,
            BankCompleteness: bank, CurrencyCompleteness: completeness, CurrencyCopper: copper is { } value ? new(value) : null);
}
