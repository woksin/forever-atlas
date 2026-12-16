using ForeverAtlas.Agenda.RunRoster.AddingSlot;
using ForeverAtlas.Agenda.RunRoster.Planning;
using ForeverAtlas.Agenda.RunRoster.Removing;
using ForeverAtlas.Agenda.RunRoster.RemovingSlot;
using ForeverAtlas.Agenda.RunRoster.Revising;
using ForeverAtlas.Agenda.RunRoster.RevisingSlot;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.RunRoster.Listing;

public record RunSlot(RunSlotId Id, SlotDetails Details);
public record RunSheet(RunSheetId Id, RunDetails Details, RunSlot[] Slots);

[ReadModel]
public record RunRosterBook(WorkspaceId Id, RunSheet[] Sheets)
{
    public static RunRosterBook Reduce(RunPlanned planned, RunRosterBook? current, EventContext context) =>
        new(planned.WorkspaceId,
            [.. current?.RetainedAt(RunRosterRules.CalendarDay(context.Occurred)) ?? [], new(planned.SheetId, planned.Details, [])]);

    public static RunRosterBook? Reduce(RunRevised revised, RunRosterBook? current, EventContext context) =>
        current?.Change(revised.SheetId, context, sheet => sheet with { Details = revised.Details });

    public static RunRosterBook? Reduce(RunSlotAdded added, RunRosterBook? current, EventContext context) =>
        current?.Change(added.SheetId, context, sheet => sheet with { Slots = [.. sheet.Slots, new(added.SlotId, added.Details)] });

    public static RunRosterBook? Reduce(RunSlotRevised revised, RunRosterBook? current, EventContext context) =>
        current?.Change(revised.SheetId, context, sheet => sheet with
        {
            Slots = [.. sheet.Slots.Select(slot => slot.Id == revised.SlotId ? slot with { Details = revised.Details } : slot)]
        });

    public static RunRosterBook? Reduce(RunSlotRemoved removed, RunRosterBook? current, EventContext context) =>
        current?.Change(removed.SheetId, context, sheet => sheet with { Slots = [.. sheet.Slots.Where(slot => slot.Id != removed.SlotId)] });

    public static RunRosterBook? Reduce(RunRemoved removed, RunRosterBook? current, EventContext context) =>
        current is null ? null : current with
        {
            Sheets = [.. current.RetainedAt(RunRosterRules.CalendarDay(context.Occurred)).Where(sheet => sheet.Id != removed.SheetId)]
        };

    public static RunRosterBook? Reduce(WorkspaceDeleted deleted, RunRosterBook? current) => null;

    internal IEnumerable<RunSheet> RetainedAt(DateOnly day) => Sheets.Where(sheet => sheet.Details.Retained(day));

    RunRosterBook Change(RunSheetId id, EventContext context, Func<RunSheet, RunSheet> change)
    {
        var day = RunRosterRules.CalendarDay(context.Occurred);
        return this with { Sheets = [.. RetainedAt(day).Select(sheet => sheet.Id == id ? change(sheet) : sheet).Where(sheet => sheet.Details.Retained(day))] };
    }
}
