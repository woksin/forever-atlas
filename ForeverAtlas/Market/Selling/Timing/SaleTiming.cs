using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Observation = ForeverAtlas.Market.Selling.Outcomes.AuctionOutcomeHistory.Observation;

namespace ForeverAtlas.Market.Selling.Timing;

/// <summary>Counts of observed mail for one local hour. Day 0 is Monday.</summary>
public record SaleTimingBucket(int Day, int Hour, int Sales, int Expiries);

/// <summary>The inclusive local weekdays and hours containing a majority of observed sale mails.</summary>
public record SaleTimingCluster(int FirstDay, int LastDay, int FirstHour, int LastHour);

/// <summary>Recent auction mail observations by local weekday and hour, not by the actual time of the sale.</summary>
[ReadModel]
public record SaleTiming(string TimeZoneId, int WindowDays, SaleTimingBucket[] Buckets, bool EnoughSales, SaleTimingCluster? Cluster)
{
    public static async Task<SaleTiming> SaleTimingInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        var zone = SaleTimingEvidence.ResolveZone(timeZoneId);
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return SaleTimingBuckets.Bucketize([], zone);

        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        var observations = workspace is { IsDeleted: false, IsDemo: false }
            ? await SaleTimingEvidence.ReadMail(workspace, models, clock.GetUtcNow()) : [];
        return SaleTimingBuckets.Bucketize(observations, zone);
    }
}

internal static class SaleTimingEvidence
{
    internal static TimeZoneInfo ResolveZone(string timeZoneId) =>
        timeZoneId is { Length: > 0 and <= 128 } && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
            ? zone : TimeZoneInfo.Utc;

    internal static async Task<IEnumerable<Observation>> ReadMail(WorkspaceContents workspace, IReadModels models, DateTimeOffset now)
    {
        var from = now.AddDays(-AuctionOutcomeHistory.Days);
        var sales = await ReadSales(models, workspace.Id, from, now);
        var expiries = await ReadExpiries(models, workspace.Id, from, now);
        var members = workspace.CharacterIds.ToHashSet();
        // These are mail observations only: Journalator's outcome timestamps do not describe when mail was seen.
        return sales.Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId?.Value, row.ObservedAt, false))
            .Concat(expiries.Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId, row.ObservedAt, false)))
            .Where(row => members.Contains(row.CharacterId.Value));
    }

    static Task<IReadOnlyList<AuctionMailOutcome>> ReadSales(IReadModels models, WorkspaceId id, DateTimeOffset from, DateTimeOffset to) =>
        models.Current<AuctionMailOutcome>(row => row.WorkspaceId == id && !row.IsSample &&
            !row.IsPending && row.Kind == AuctionMailKind.Sale && row.ObservedAt >= from && row.ObservedAt <= to);

    static Task<IReadOnlyList<ReturnedAuctionMail>> ReadExpiries(IReadModels models, WorkspaceId id, DateTimeOffset from, DateTimeOffset to) =>
        models.Current<ReturnedAuctionMail>(row => row.WorkspaceId == id && !row.IsSample &&
            row.Kind == AuctionMailKind.Expired && row.ObservedAt >= from && row.ObservedAt <= to);
}

internal static class SaleTimingBuckets
{
    const int MinimumSales = 10;
    const int DaysPerWeek = 7;
    const int HoursPerDay = 24;
    const int ClusterHours = 5;

    internal static SaleTiming Bucketize(IEnumerable<Observation> observations, TimeZoneInfo zone)
    {
        var buckets = Enumerable.Range(0, DaysPerWeek * HoursPerDay)
            .Select(index => new SaleTimingBucket(index / HoursPerDay, index % HoursPerDay, 0, 0)).ToArray();
        var saleCount = 0;
        foreach (var observation in observations)
        {
            var local = TimeZoneInfo.ConvertTime(observation.At, zone);
            var day = ((int)local.DayOfWeek + DaysPerWeek - (int)DayOfWeek.Monday) % DaysPerWeek;
            var index = day * HoursPerDay + local.Hour;
            var bucket = buckets[index];
            if (observation.Kind == AuctionMailKind.Sale)
            {
                buckets[index] = bucket with { Sales = bucket.Sales + 1 };
                saleCount++;
            }
            else if (observation.Kind == AuctionMailKind.Expired)
            {
                buckets[index] = bucket with { Expiries = bucket.Expiries + 1 };
            }
        }

        var enoughSales = saleCount >= MinimumSales;
        return new(zone.Id, AuctionOutcomeHistory.Days, buckets, enoughSales, enoughSales ? FindCluster(buckets, saleCount) : null);
    }

    // Look for a majority in at most two consecutive weekdays and five consecutive local hours.
    // If the evidence is diffuse, do not present the busiest window as a reliable pattern.
    static SaleTimingCluster? FindCluster(SaleTimingBucket[] buckets, int totalSales)
    {
        var window = (from day in Enumerable.Range(0, DaysPerWeek)
                      from hour in Enumerable.Range(0, HoursPerDay - ClusterHours + 1)
                      let nextDay = (day + 1) % DaysPerWeek
                      let cells = buckets.Skip(day * HoursPerDay + hour).Take(ClusterHours)
                          .Concat(buckets.Skip(nextDay * HoursPerDay + hour).Take(ClusterHours))
                          .Where(bucket => bucket.Sales > 0).ToArray()
                      select (Cells: cells, Sales: cells.Sum(bucket => bucket.Sales))).MaxBy(candidate => candidate.Sales);
        if (window.Sales <= totalSales / 2) return null;
        return new(window.Cells[0].Day, window.Cells[^1].Day, window.Cells.Min(bucket => bucket.Hour), window.Cells.Max(bucket => bucket.Hour));
    }
}
