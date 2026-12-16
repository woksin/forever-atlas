using ForeverAtlas.Agenda.LentAndOwed.Closing;
using ForeverAtlas.Agenda.LentAndOwed.Recording;
using ForeverAtlas.Agenda.LentAndOwed.Removing;
using ForeverAtlas.Agenda.LentAndOwed.Reopening;
using ForeverAtlas.Agenda.LentAndOwed.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.LentAndOwed.Listing;

[ReadModel]
public record LentAndOwedBook(WorkspaceId Id, LentAndOwedEntry[] Entries)
{
    internal const int MaximumEntries = 300;

    public static LentAndOwedBook Reduce(LentAndOwedRecorded recorded, LentAndOwedBook? current, EventContext context) =>
        new(recorded.WorkspaceId, [.. current?.RetainedAt(context.Occurred) ?? [], new(recorded.EntryId, recorded.Terms, context.Occurred)]);

    public static LentAndOwedBook? Reduce(LentAndOwedRevised revised, LentAndOwedBook? current, EventContext context) =>
        current?.Change(revised.EntryId, context.Occurred, entry => entry with { Terms = revised.Terms });

    public static LentAndOwedBook? Reduce(LentAndOwedClosed closed, LentAndOwedBook? current, EventContext context) =>
        current?.Change(closed.EntryId, context.Occurred, entry => entry.ClosedAt is null
            ? entry with { ClosedAt = context.Occurred, Resolution = closed.Resolution }
            : entry);

    public static LentAndOwedBook? Reduce(LentAndOwedReopened reopened, LentAndOwedBook? current, EventContext context) =>
        current?.Change(reopened.EntryId, context.Occurred, entry => entry with { ClosedAt = null, Resolution = null });

    public static LentAndOwedBook? Reduce(LentAndOwedRemoved removed, LentAndOwedBook? current, EventContext context) =>
        current is null ? null : current with { Entries = [.. current.RetainedAt(context.Occurred).Where(entry => entry.Id != removed.EntryId)] };

    public static LentAndOwedBook? Reduce(WorkspaceDeleted deleted, LentAndOwedBook? current) => null;

    internal IEnumerable<LentAndOwedEntry> RetainedAt(DateTimeOffset at) => Entries.Where(entry => LoanRules.Retained(entry, at));

    LentAndOwedBook Change(LentAndOwedId id, DateTimeOffset at, Func<LentAndOwedEntry, LentAndOwedEntry> change) =>
        this with { Entries = [.. RetainedAt(at).Select(entry => entry.Id == id ? change(entry) : entry)] };
}
