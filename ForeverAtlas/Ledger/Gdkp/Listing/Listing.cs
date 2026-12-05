using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Gdkp.Listing;

public record GdkpCashRow(LedgerEntryId Id, CharacterId? CharacterId, string Raid, string RaidDate, CashDirection Direction, long Copper);

public record GdkpRaidWeek(string WeekStart, long ReceivedCopper, long PaidCopper, long NetCopper, int Entries);

/// <summary>The player's own GDKP rows and their recorded cut by Monday–Sunday calendar week.</summary>
[ReadModel]
public record GdkpLedger(GdkpCashRow[] Rows, GdkpRaidWeek[] Weeks)
{
    public static ISubject<GdkpLedger> GdkpInWorkspace(WorkspaceId workspaceId, CharacterId? characterId, IReadModels rm) =>
        rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId && entry.Category == LedgerCategory.Gdkp && !entry.IsVoided)
            .Select(entries => Build(entries.Where(entry => characterId is null || entry.CharacterId == characterId)))
            .AsLiveQuery();

    static GdkpLedger Build(IEnumerable<LedgerEntry> entries)
    {
        var rows = entries.OrderByDescending(entry => entry.HappenedAt).ThenBy(entry => entry.Id.Value)
            .Select(entry => new GdkpCashRow(entry.Id, entry.CharacterId, entry.Description!, GdkpRaidDate.FromLedgerDate(entry.HappenedAt), entry.Direction, entry.Amount.Value))
            .ToArray();
        GdkpRaidWeek[] weeks = [.. rows.GroupBy(row => Monday(row.RaidDate)).OrderByDescending(week => week.Key).Select(Summarize)];
        return new(rows, weeks);
    }

    static DateOnly Monday(string date)
    {
        var day = DateOnly.ParseExact(date, GdkpRaidDate.Format, CultureInfo.InvariantCulture);
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }

    static GdkpRaidWeek Summarize(IGrouping<DateOnly, GdkpCashRow> week)
    {
        var received = week.Where(row => row.Direction == CashDirection.Income).Sum(row => row.Copper);
        var paid = week.Where(row => row.Direction == CashDirection.Expense).Sum(row => row.Copper);
        return new(week.Key.ToString(GdkpRaidDate.Format, CultureInfo.InvariantCulture), received, paid, received - paid, week.Count());
    }
}
