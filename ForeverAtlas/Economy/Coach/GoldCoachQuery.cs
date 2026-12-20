using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Today.ActivityYield;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Economy.Coach;

internal static class GoldCoachQuery
{
    const int Window = 30;

    internal static async Task<GoldCoach> Read(WorkspaceId workspaceId, IReadModels models, TimeProvider clock,
        CoachMarketInputs? market, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return Empty(now);
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value).WaitAsync(token);
        if (workspace is not { IsDeleted: false }) return Empty(now);

        var mix = workspace.IsDemo ? [] : await LedgerMix(workspaceId, models, now, token);
        var activity = await ActivityYieldComparison.ActivityYieldForWorkspace(workspaceId, Window, models, clock).FirstAsync().ToTask(token);
        var auctions = workspace.IsDemo
            ? CoachAuctionEvidence.Empty
            : await CoachAuctionEvidence.Read(workspace, models, clock, now, market, token);
        return new(now, Window, workspace.IsDemo, GoldCoach.HeadlineFor(mix), mix, activity.Activities,
            GoldCoach.Leaks(mix, auctions.Outcomes, auctions.Protected), GoldCoach.Plays(activity.Activities, auctions.Held, auctions.Bands, auctions.Protected));
    }

    static GoldCoach Empty(DateTimeOffset now) => new(now, Window, false, null, [], [], new(null, null, []), new(null, [], null));

    static async Task<CoachCategoryShare[]> LedgerMix(WorkspaceId workspaceId, IReadModels models, DateTimeOffset now, CancellationToken token)
    {
        var lines = await LedgerStatement.ReadLines(workspaceId, models, token);
        var from = now.AddDays(-Window);
        return GoldCoach.CategoryShares(LedgerMath.ByCategory(lines.Where(line => LedgerMath.IsCounted(line) && line.At >= from && line.At <= now)));
    }
}
