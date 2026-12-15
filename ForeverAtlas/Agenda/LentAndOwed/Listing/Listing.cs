using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.LentAndOwed.Listing;

[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record LentAndOwedLog(LentAndOwedRow[] Open, LentAndOwedEntry[] Closed)
{
    [NotAnExport("The owner's private, manually typed lent and owed log, not a downloadable artifact.")]
    public static async Task<LentAndOwedLog> LentAndOwedInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return new([], []);
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (!LoanRules.Active(workspace, workspaceId)) return new([], []);
        var book = await models.GetInstanceById<LentAndOwedBook>(workspaceId.Value);
        return Present(book?.Id == workspaceId ? book : null, clock.GetUtcNow(), PlayerZone(timeZoneId));
    }

    internal static LentAndOwedLog Present(LentAndOwedBook? book, DateTimeOffset now, TimeZoneInfo zone)
    {
        var entries = book?.RetainedAt(now).ToArray() ?? [];
        var today = LocalDay(now, zone);
        var open = entries.Where(entry => entry.ClosedAt is null)
            .OrderBy(entry => entry.Terms.ReturnBy ?? DateOnly.MaxValue)
            .ThenBy(entry => entry.RecordedAt)
            .Select(entry => new LentAndOwedRow(entry, Math.Max(0, today.DayNumber - LocalDay(entry.RecordedAt, zone).DayNumber), Reminder(entry.Terms.ReturnBy, today)));
        return new([.. open], [.. entries.Where(entry => entry.ClosedAt is not null).OrderByDescending(entry => entry.ClosedAt)]);
    }

    static TimeZoneInfo PlayerZone(string timeZoneId) =>
        timeZoneId is { Length: > 0 and <= 128 }
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
        && (zone.HasIanaId || timeZoneId == "UTC") ? zone : TimeZoneInfo.Utc;

    static DateOnly LocalDay(DateTimeOffset instant, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    static LoanReminder Reminder(DateOnly? returnBy, DateOnly today) => returnBy is { } due
        ? (due.DayNumber - today.DayNumber) switch
        {
            < 0 => LoanReminder.Overdue,
            <= 3 => LoanReminder.DueSoon,
            _ => LoanReminder.None
        }
        : LoanReminder.None;
}
