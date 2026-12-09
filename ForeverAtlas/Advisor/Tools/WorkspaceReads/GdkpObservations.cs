using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Gdkp.Listing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<GdkpObservations> Gdkp(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var ledger = await First(GdkpLedger.GdkpInWorkspace(scope.WorkspaceId, null, _models), token);
        var workspace = await _models.GetInstanceById<WorkspaceContents>(scope.WorkspaceId.Value).WaitAsync(token);
        var asOf = _clock.GetUtcNow();
        var provenance = new Provenance("Forever Atlas player-entered GDKP ledger", asOf, workspace is not null && workspace.Id == scope.WorkspaceId ? workspace.IsDemo : null);
        var dates = new[] { SourceAge("Player-entered raid date, not an observed timestamp", asOf, (DateTimeOffset?)null) };
        var weeks = ledger.Weeks.Select(week => week.WeekStart is null
            ? new ScreenObservation("gdkp-week:unplaced", "gdkpWeekNotPlaced", Knowledge.Known, week, dates)
            : new ScreenObservation($"gdkp-week:{week.Region}:{week.WeekStart}", "gdkpRegionalRaidWeek", Knowledge.Known, week, dates));
        var rows = ledger.Rows.Select(row => new ScreenObservation($"gdkp:{row.Id.Value:N}", "gdkpEntry", Knowledge.Known,
            new { CharacterId = row.CharacterId?.Value, Raid = Clip(row.Raid), row.RaidDate, Direction = row.Direction.ToString(), row.Copper }, dates));
        return new(Observations(weeks, page, provenance), Observations(rows, page, provenance));
    }
}

internal sealed record GdkpObservations(ObservationPage<ScreenObservation> RaidWeeks, ObservationPage<ScreenObservation> Entries);
