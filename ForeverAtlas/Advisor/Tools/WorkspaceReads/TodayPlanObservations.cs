using ForeverAtlas.Today.Advice.Current;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<RankedActivity[]> TodayPlan(WorkspaceToolScope scope, CancellationToken token)
    {
        var advice = await TodayAdvice.AdviceForWorkspace(scope.WorkspaceId, "", _models, _clock, _prices, _vendorPrices, _contentCatalog, allowSharedMarket: false, _snapshots).WaitAsync(token);
        return [.. advice.Activities.Take(5)];
    }
}
