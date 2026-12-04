using Cratis.Arc.EntityFrameworkCore.Concepts;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Today.Overview;
using ForeverAtlas.Workspaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Today.Overview.for_AccountSummary;

public class when_summarizing_workspace_observations : Specification
{
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly WorkspaceId _unobserved = WorkspaceId.New();
    readonly SqliteConnection _connection = new("Data Source=:memory:");
    ForeverAtlasDbContext _db = null!;
    AccountSummary _summary = null!;
    AccountSummary _withoutCompleteCurrency = null!;

    async Task Establish()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(_connection).AddConceptAsSupport().Options;
        _db = new(options);
        await _db.Database.EnsureCreatedAsync();
        await Insert(_workspace, _now, SectionCompleteness.Complete, 125, SectionCompleteness.Complete);
        await Insert(_workspace, _now.AddDays(-7), SectionCompleteness.Complete, 0, SectionCompleteness.Unknown);
        await Insert(_workspace, _now.AddDays(-8), SectionCompleteness.Partial, 900, SectionCompleteness.Unknown);
        await Insert(_unobserved, _now, SectionCompleteness.Partial, null, SectionCompleteness.Unknown);
    }

    async Task Because()
    {
        var clock = new FakeTimeProvider(_now);
        _summary = await AccountSummary.SummaryForWorkspace(_workspace, _db, clock);
        _withoutCompleteCurrency = await AccountSummary.SummaryForWorkspace(_unobserved, _db, clock);
    }

    async Task Destroy()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void should_sum_only_complete_currency_in_the_workspace() => _summary.ObservedLiquidCopper.ShouldEqual(125L);

    [Fact]
    public void should_not_report_a_zero_total_when_no_currency_is_complete() => _withoutCompleteCurrency.ObservedLiquidCopper.ShouldBeNull();

    [Fact]
    public void should_mark_only_observations_older_than_seven_days_stale() => _summary.StaleCount.ShouldEqual(1);

    [Fact]
    public void should_treat_observed_zero_as_known_currency() => _summary.CharactersWithUnknownCurrency.ShouldEqual(1);

    Task Insert(WorkspaceId workspace, DateTimeOffset at, SectionCompleteness completeness, long? copper, SectionCompleteness bank) =>
        _db.Database.ExecuteSqlAsync($"""
            INSERT INTO CharacterDirectory
                (Id, WorkspaceId, Name, Region, Ruleset, LastObservedAt, IsDemo, BagsCompleteness, BankCompleteness, CurrencyCompleteness, CurrencyCopper)
            VALUES ({Guid.NewGuid()}, {workspace.Value}, {"Fixture Mage"}, {"Unknown"}, {"Unknown"}, {at},
                {false}, {(int)SectionCompleteness.Unknown}, {(int)bank}, {(int)completeness}, {copper})
            """);
}
