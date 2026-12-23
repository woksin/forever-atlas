using System.Reactive.Linq;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Recap.TimeCapsules.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.TimeCapsules;

[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record TimeCapsuleOpening(bool HasRecentOpening)
{
    [NotAnExport("A private workspace indicator, without targets or notes.")]
    public static ISubject<TimeCapsuleOpening> RecentTimeCapsuleOpening(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        CapsuleReads.Observe(workspaceId, models, clock)
            .Select(rows => new TimeCapsuleOpening(rows.Any(row => row.RecentlyOpened))).DistinctUntilChanged().AsLiveQuery();
}
