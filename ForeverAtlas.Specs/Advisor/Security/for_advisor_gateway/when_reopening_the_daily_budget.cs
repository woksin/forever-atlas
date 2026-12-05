using ForeverAtlas.Advisor;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Advisor.Security.for_advisor_gateway;

public class when_reopening_the_daily_budget
{
    [Fact]
    public void should_enforce_the_same_workspace_limit_until_the_next_utc_day()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 11, 23, 59, 0, TimeSpan.Zero));
        var directory = Path.Combine(Path.GetTempPath(), $"atlas-advisor-budget-spec-{Guid.NewGuid():N}");
        var path = Path.Combine(directory, "budget.sqlite");
        var workspace = WorkspaceId.New();
        try
        {
            var budget = new AdvisorBudget(clock, path);
            for (var request = 0; request < 60; request++) Assert.True(budget.TryAcquire(workspace));
            var reopened = new AdvisorBudget(clock, path);
            Assert.Equal(0, reopened.RemainingToday(workspace));
            Assert.False(reopened.TryAcquire(workspace));
            Assert.True(reopened.TryAcquire(WorkspaceId.New()));

            clock.Advance(TimeSpan.FromMinutes(1));
            Assert.Equal(60, reopened.RemainingToday(workspace));
            Assert.True(reopened.TryAcquire(workspace));
            Assert.Equal(59, reopened.RemainingToday(workspace));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
