using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Charts;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Reputation.ObservationHistory;

/// <summary>Observed standing ranks at one snapshot time, not estimates of cumulative reputation.</summary>
[ReadModel]
public record ReputationTrend(DateTimeOffset At, ReputationRankReading[] Ranks)
{
    public static ISubject<IEnumerable<ReputationTrend>> ReputationTrendsForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        ProgressChartRoster.ObserveMembers(workspaceId, characterId, models)
            .Select(ids => ids.Length == 0 ? Observable.Return<IEnumerable<ReputationTrend>>([]) :
                models.Observe<ReputationObservationHistory>(row => ids.Contains(row.Id)).Select(ReputationTrendSeries.From))
            .Switch().AsLiveQuery();
}
