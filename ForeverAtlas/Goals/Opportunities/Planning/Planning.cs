using System.Reactive.Linq;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Opportunities.Planning;

public record CollectionClaim(CollectionKind Kind, CollectibleId CollectibleId);

[ReadModel]
public record PlannedBlock(int? SharedRun, int Minutes, CollectionClaim[] Claims)
{
    public static ISubject<IEnumerable<PlannedBlock>> OpportunitiesInWorkspace(WorkspaceId workspaceId, int budgetMinutes, IReadModels rm, ICollectionBlockSource source) =>
        rm.Observe<CollectionGoalBook>(book => book.Id == workspaceId && !book.IsDeleted)
            .Select(books => OpportunityPlanner.Plan(source, books.SelectMany(book => book.Targets), budgetMinutes))
            .AsLiveQuery();
}
