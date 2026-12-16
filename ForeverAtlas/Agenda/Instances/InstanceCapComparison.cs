using ForeverAtlas.Agenda.Instances.Tracking;

namespace ForeverAtlas.Agenda.Instances;

static class InstanceCapComparison
{
    static readonly TimeSpan _day = TimeSpan.FromDays(1);
    static readonly InstanceCapScenario _nova = new("Nova Instance Tracker fan-site description",
        "https://wowforeveraddons.com/category/utility", 5, 30);

    internal static InstanceCapScenario ReportedHourlyDefault { get; } = new("Alts Forever README",
        "https://github.com/KadmaiDev/AltsForever/blob/21735c9fa6f7463d38864c19f980a8fa17f1706e/README.md", InstanceCapRules.DefaultEntriesPerHour, null);

    internal static InstanceCapEstimate Evaluate(IEnumerable<DateTimeOffset> entries, InstanceEntryLog? settings, DateTimeOffset now, DateTimeOffset? observedAt)
    {
        var day = entries.Where(entry => entry > now - _day && entry <= now).Order().ToArray();
        var hour = day.Where(entry => entry > now - InstanceCapRules.Window).ToArray();
        var hourlyLimit = settings?.CapPerHour;
        var dailyLimit = settings?.CapPerDay;
        InstanceCapScenario[] scenarios = hourlyLimit.HasValue || dailyLimit.HasValue
            ? [ReportedHourlyDefault, _nova, new("Player settings", null, hourlyLimit, dailyLimit)]
            : [ReportedHourlyDefault, _nova];

        if (!HasRecentEvidence(now, observedAt))
            return new(hour.Length, day.Length, scenarios, now, null, null);

        var slots = scenarios.Select(scenario => NextSlot(scenario, hour, day) ?? now).ToArray();
        return new(hour.Length, day.Length, scenarios, now, slots.Min(), slots.Max());
    }

    static bool HasRecentEvidence(DateTimeOffset now, DateTimeOffset? observedAt)
    {
        var age = now - observedAt;
        return age >= TimeSpan.Zero && age <= InstanceCapRules.Window;
    }

    static DateTimeOffset? NextSlot(InstanceCapScenario scenario, DateTimeOffset[] hour, DateTimeOffset[] day)
    {
        var hourly = scenario.EntriesPerHour is int hourlyCap ? InstanceCapRules.NextSlot(hour, hourlyCap, InstanceCapRules.Window) : null;
        var daily = scenario.EntriesPerDay is int dailyCap ? InstanceCapRules.NextSlot(day, dailyCap, _day) : null;
        return hourly is null || daily > hourly ? daily : hourly;
    }
}
