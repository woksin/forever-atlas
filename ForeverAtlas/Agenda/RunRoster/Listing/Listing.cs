using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.RunRoster.Listing;

[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record RunRoster(RunSheet[] Upcoming, RunSheet[] Recent)
{
    [NotAnExport("The owner's private, manually typed run roster, not a downloadable artifact.")]
    public static async Task<RunRoster> RunRosterInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return new([], []);
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (!RunRosterRules.Active(workspace, workspaceId)) return new([], []);
        var book = await models.GetInstanceById<RunRosterBook>(workspaceId.Value);
        if (book is null || book.Id != workspaceId) return new([], []);

        var now = clock.GetUtcNow();
        // Retention counts UTC days, like the commands; upcoming and recent follow the player's own calendar day.
        var runs = book.RetainedAt(RunRosterRules.CalendarDay(now)).ToArray();
        var today = RunRosterRules.LocalDay(now, timeZoneId);
        return new([.. runs.Where(run => run.Details.Date >= today).OrderBy(run => run.Details.Date)],
            [.. runs.Where(run => run.Details.Date < today).OrderByDescending(run => run.Details.Date)]);
    }
}
