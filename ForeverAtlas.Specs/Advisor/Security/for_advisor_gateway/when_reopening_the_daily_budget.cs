using ForeverAtlas.Advisor;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_reopening_the_daily_budget
{
    [Theory]
    [InlineData(false, 60)]
    [InlineData(true, 1_000)]
    public void should_enforce_the_same_workspace_limit_until_the_next_utc_day(bool mcp, int limit)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 11, 23, 59, 0, TimeSpan.Zero));
        var directory = Path.Combine(Path.GetTempPath(), $"atlas-advisor-budget-spec-{Guid.NewGuid():N}");
        var path = Path.Combine(directory, "budget.sqlite");
        var workspace = WorkspaceId.New();
        var foreign = WorkspaceId.New();
        bool Acquire(AdvisorBudget budget, WorkspaceId scope) => mcp ? budget.TryAcquireMcp(scope) : budget.TryAcquire(scope);
        try
        {
            var budget = new AdvisorBudget(clock, path);
            for (var request = 0; request < limit; request++) Assert.True(Acquire(budget, workspace));
            var reopened = new AdvisorBudget(clock, path);
            Assert.False(Acquire(reopened, workspace));
            Assert.True(Acquire(reopened, foreign));

            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.True(Acquire(reopened, workspace));
            Assert.Equal(mcp ? 60 : 59, reopened.RemainingToday(workspace));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
