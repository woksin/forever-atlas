using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Gdkp.Listing;

public record GdkpCashRow(LedgerEntryId Id, CharacterId? CharacterId, string Raid, string RaidDate, CashDirection Direction, long Copper);

/// <summary>A regional reset week, or the unplaced total when both region and start are null.</summary>
public record GdkpRaidWeek(string? Region, string? WeekStart, long ReceivedCopper, long PaidCopper, long NetCopper, int Entries);

/// <summary>The player's own GDKP rows and their recorded cut by regional reset week.</summary>
[ReadModel]
public record GdkpLedger(GdkpCashRow[] Rows, GdkpRaidWeek[] Weeks)
{
    public static ISubject<GdkpLedger> GdkpInWorkspace(WorkspaceId workspaceId, CharacterId? characterId, IReadModels rm) =>
        rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId && entry.Category == LedgerCategory.Gdkp && !entry.IsVoided)
            .CombineLatest(rm.Observe<CharacterDirectoryEntry>(owner => owner.WorkspaceId == workspaceId),
                (entries, roster) => Build(entries.Where(entry => characterId is null || entry.CharacterId == characterId), roster))
            .AsLiveQuery();

    static GdkpLedger Build(IEnumerable<LedgerEntry> entries, IEnumerable<CharacterDirectoryEntry> roster)
    {
        var rows = entries.OrderByDescending(entry => entry.HappenedAt).ThenBy(entry => entry.Id.Value)
            .Select(entry => new GdkpCashRow(entry.Id, entry.CharacterId, entry.Description!, GdkpRaidDate.FromLedgerDate(entry.HappenedAt), entry.Direction, entry.Amount.Value))
            .ToArray();
        var regions = roster.ToDictionary(owner => owner.Id, owner => owner.Region);
        GdkpRaidWeek[] weeks = [.. rows.GroupBy(row => WeekOf(row, regions))
            .OrderByDescending(week => week.Key.Start).ThenBy(week => week.Key.Region, StringComparer.Ordinal).Select(Summarize)];
        return new(rows, weeks);
    }

    static (string? Region, DateOnly? Start) WeekOf(GdkpCashRow row, IReadOnlyDictionary<CharacterId, GameRegion> regions)
    {
        if (row.CharacterId is not { } id || !regions.TryGetValue(id, out var region)) return default;
        var rule = ResetScheduleFixture.Rules.SingleOrDefault(rule => rule.Cadence == ResetCadence.Weekly && rule.Region == region);
        if (rule?.Day is not { } resetDay) return default;

        // The player gave a date, not a time: the entire reset date counts in the new week.
        var date = DateOnly.ParseExact(row.RaidDate, GdkpRaidDate.Format, CultureInfo.InvariantCulture);
        var elapsedDays = ((int)date.DayOfWeek - (int)resetDay + 7) % 7;
        return date.DayNumber < elapsedDays ? default : (rule.Region.Value, date.AddDays(-elapsedDays));
    }

    static GdkpRaidWeek Summarize(IGrouping<(string? Region, DateOnly? Start), GdkpCashRow> week)
    {
        var received = week.Where(row => row.Direction == CashDirection.Income).Sum(row => row.Copper);
        var paid = week.Where(row => row.Direction == CashDirection.Expense).Sum(row => row.Copper);
        return new(week.Key.Region, week.Key.Start?.ToString(GdkpRaidDate.Format, CultureInfo.InvariantCulture),
            received, paid, received - paid, week.Count());
    }
}
