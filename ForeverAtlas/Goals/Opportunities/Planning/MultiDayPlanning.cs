using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Opportunities.Planning;

public record PlannedDay(string Date, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, int BudgetMinutes, PlannedBlock[] Blocks);

[ReadModel]
public record MultiDayPlan(PlannedDay[] Days, int UnscheduledClaims, string? InputError = null)
{
    public static ISubject<MultiDayPlan> MultiDayPlanInWorkspace(
        WorkspaceId workspaceId, PlanStartDate? startDate, string? timeZoneId, int[]? dailyBudgets, IReadModels rm, ICollectionBlockSource source)
    {
        var horizon = MakeHorizon(startDate?.Value, timeZoneId, dailyBudgets);
        if (horizon.InputError is not null) return new BehaviorSubject<MultiDayPlan>(horizon);

        return rm.Observe<CollectionGoalBook>(book => book.Id == workspaceId && !book.IsDeleted)
            .Select(books => Schedule(horizon.Days, source, books.SelectMany(book => book.Targets)))
            .AsLiveQuery();
    }

    static MultiDayPlan MakeHorizon(string? startDate, string? timeZoneId, int[]? dailyBudgets)
    {
        if (!DateOnly.TryParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.Year is < 2 or > 9998)
            return new([], 0, "Enter a valid start date.");
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return new([], 0, "Enter a recognized time zone, such as UTC or America/New_York.");
        if (dailyBudgets is not { Length: 7 } || dailyBudgets.Any(minutes => minutes is < 0 or > 480))
            return new([], 0, "Enter seven daily budgets from 0 to 480 minutes.");

        return BuildHorizon(date, zone, dailyBudgets);
    }

    static MultiDayPlan BuildHorizon(DateOnly date, TimeZoneInfo zone, int[] dailyBudgets)
    {
        var days = new PlannedDay[dailyBudgets.Length];
        for (var index = 0; index < days.Length; index++)
        {
            var day = date.AddDays(index);
            if (!TryDayStart(day, zone, out var start) || !TryDayStart(day.AddDays(1), zone, out var end))
                return new([], 0, "This week includes a missing or ambiguous midnight in the chosen time zone.");
            if (end <= start || dailyBudgets[index] > (end - start).TotalMinutes)
                return new([], 0, "A daily budget does not fit its date in the chosen time zone.");

            days[index] = new(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), start, end, dailyBudgets[index], []);
        }
        return new(days, 0);
    }

    static bool TryDayStart(DateOnly date, TimeZoneInfo zone, out DateTimeOffset start)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue);
        start = default;
        if (zone.IsInvalidTime(midnight) || zone.IsAmbiguousTime(midnight)) return false;
        start = TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
        return true;
    }

    // Reuse the exact single-session selection in date order, without claiming a week-wide optimum.
    static MultiDayPlan Schedule(PlannedDay[] days, ICollectionBlockSource source, IEnumerable<CollectionTarget> targets)
    {
        var remaining = targets.Where(target => target.ManuallyAcquiredAt is null).ToArray();
        var scheduled = new List<PlannedDay>(days.Length);
        foreach (var day in days)
        {
            var blocks = OpportunityPlanner.Plan(source, remaining, day.BudgetMinutes).ToArray();
            scheduled.Add(day with { Blocks = blocks });
            if (blocks.Length == 0) continue;

            // The source partitions claims. Removing every claim in a chosen block also retires its shared run.
            var claims = blocks.SelectMany(block => block.Claims).ToHashSet();
            remaining = [.. remaining.Where(target => !claims.Contains(new(target.Kind, target.CollectibleId)))];
        }
        return new([.. scheduled], remaining.Select(target => new CollectionClaim(target.Kind, target.CollectibleId)).Distinct().Count());
    }
}
