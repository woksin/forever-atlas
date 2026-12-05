using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.WeekPlan.Listing;

/// <summary>
/// A block of intended play the player put on a day. It is a plan, not an observation: nothing here says the
/// activity happened, and the day and start are the player's local calendar date and wall-clock minute.
/// </summary>
[ReadModel]
public record WeekBlock(
    WeekBlockId Id,
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    string Kind,
    string Title,
    string Day,
    int StartMinute,
    int Minutes,
    string Source,
    Guid? SourceId,
    DateTimeOffset PlacedAt)
{
    public static ISubject<IEnumerable<WeekBlock>> WeekBlocksInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<WeekBlock>(block => block.WorkspaceId == workspaceId);

    public static WeekBlock Reduce(WeekBlockPlaced placed, WeekBlock? current, EventContext context) =>
        current ?? new(
            new WeekBlockId(Guid.Parse(context.EventSourceId.Value)),
            placed.WorkspaceId,
            placed.CharacterId,
            placed.Kind,
            placed.Title,
            placed.Day,
            placed.StartMinute,
            placed.Minutes,
            placed.Source,
            placed.SourceId,
            context.Occurred);

    public static WeekBlock? Reduce(WeekBlockMoved moved, WeekBlock? current) =>
        current is null ? null : current with { Day = moved.Day, StartMinute = moved.StartMinute, Minutes = moved.Minutes };

    public static WeekBlock? Reduce(WeekBlockRemoved removed, WeekBlock? current) => null;

    public static WeekBlock? Reduce(WorkspaceItemRemoved removed, WeekBlock? current) => null;
}
