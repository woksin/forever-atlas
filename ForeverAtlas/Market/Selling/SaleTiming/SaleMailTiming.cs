using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.SaleTiming;

/// <summary>A local weekday or hour. Counts and proceeds are withheld together for small samples.</summary>
public record SaleMailTimingBucket(int Slot, int? Count = null, string? NetCopper = null);

/// <summary>Two independent groupings of the workspace's settled sale invoices, not of market activity.</summary>
[ReadModel]
public record SaleMailTiming(string TimeZoneId, int MinimumSampleCount, SaleMailTimingBucket[] Weekdays, SaleMailTimingBucket[] Hours)
{
    const int MinimumCount = 5;
    static readonly TimeSpan _classicMailLifetime = TimeSpan.FromDays(30);

    public static async Task<SaleMailTiming> SaleMailTimingInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models)
    {
        var zone = PlayerZone(timeZoneId);
        var empty = new SaleMailTiming(zone.Id, MinimumCount, [], []);
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false }) return empty;

        // Invoice streams already deduplicate repeated observations. Don't union them with Ledger:
        // a matching cash row has no expiry of its own and would add a second sample for the sale.
        var invoices = await models.Current<AuctionMailOutcome>(row => row.WorkspaceId == workspaceId && !row.IsSample &&
            !row.IsPending && row.Kind == AuctionMailKind.Sale && row.MailExpiresAt != null);
        var sales = invoices.Select(row => Estimate(row, zone)).OfType<LocalSale>().ToArray();
        return sales.Length == 0 ? empty : new(zone.Id, MinimumCount,
            Buckets(sales.ToLookup(sale => (int)sale.Sent.DayOfWeek), Enumerable.Range(1, 7).Select(day => day % 7)),
            Buckets(sales.ToLookup(sale => sale.Sent.Hour), Enumerable.Range(0, 24)));
    }

    static TimeZoneInfo PlayerZone(string timeZoneId) =>
        timeZoneId is { Length: > 0 and <= 128 } && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
            ? zone : TimeZoneInfo.Utc;

    static LocalSale? Estimate(AuctionMailOutcome invoice, TimeZoneInfo zone)
    {
        if (invoice.MailExpiresAt is not { } expires || expires <= DateTimeOffset.UnixEpoch + _classicMailLifetime) return null;
        var sent = expires - _classicMailLifetime;
        return sent <= invoice.ObservedAt ? new(TimeZoneInfo.ConvertTime(sent, zone), invoice.SignedCopper) : null;
    }

    static SaleMailTimingBucket[] Buckets(ILookup<int, LocalSale> sales, IEnumerable<int> slots) =>
        [.. slots.Select(slot => Bucket(slot, sales[slot]))];

    static SaleMailTimingBucket Bucket(int slot, IEnumerable<LocalSale> sales)
    {
        var count = sales.Count();
        return count < MinimumCount ? new(slot) : new(slot, count,
            sales.Sum(sale => (decimal)sale.NetCopper).ToString(CultureInfo.InvariantCulture));
    }

    sealed record LocalSale(DateTimeOffset Sent, long NetCopper);
}
