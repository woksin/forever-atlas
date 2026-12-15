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
    public static async Task<LentAndOwedLog> LentAndOwedInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return new([], []);
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (!LoanRules.Active(workspace, workspaceId)) return new([], []);
        var book = await models.GetInstanceById<LentAndOwedBook>(workspaceId.Value);
        return Present(book?.Id == workspaceId ? book : null, clock.GetUtcNow());
    }

    internal static LentAndOwedLog Present(LentAndOwedBook? book, DateTimeOffset now)
    {
        var entries = book?.RetainedAt(now).ToArray() ?? [];
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var open = entries.Where(entry => entry.ClosedAt is null)
            .OrderBy(entry => LoanRules.ReturnDay(entry.Terms.ReturnBy) ?? DateOnly.MaxValue)
            .ThenBy(entry => entry.RecordedAt)
            .Select(entry => new LentAndOwedRow(entry, Math.Max(0, (now - entry.RecordedAt).Days), Reminder(entry.Terms.ReturnBy, today)));
        return new([.. open], [.. entries.Where(entry => entry.ClosedAt is not null).OrderByDescending(entry => entry.ClosedAt)]);
    }

    static LoanReminder Reminder(LoanReturnDate? returnBy, DateOnly today) => LoanRules.ReturnDay(returnBy) is { } due
        ? (due.DayNumber - today.DayNumber) switch
        {
            < 0 => LoanReminder.Overdue,
            <= 3 => LoanReminder.DueSoon,
            _ => LoanReminder.None
        }
        : LoanReminder.None;
}
