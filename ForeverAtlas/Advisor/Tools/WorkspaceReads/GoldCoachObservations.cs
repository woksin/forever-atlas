using ForeverAtlas.Economy.Coach;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public Task<GoldCoach> GoldCoach(WorkspaceToolScope scope, CancellationToken token) =>
        GoldCoachQuery.Read(scope.WorkspaceId, _models, _clock, market: null, token);
}
