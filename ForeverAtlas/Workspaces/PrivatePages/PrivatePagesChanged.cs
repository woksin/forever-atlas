using System.Reactive.Linq;
using System.Text.Json;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.Splits;

namespace ForeverAtlas.Workspaces.PrivatePages;

[ReadModel]
public record PrivatePagesChanged(Guid Token)
{
    // No LocalOperation: the signal carries no private content. The pages still read through their protected queries.
    public static ISubject<PrivatePagesChanged> PrivatePagesChangedInWorkspace(WorkspaceId workspaceId, IReadModels models)
    {
        if (workspaceId == WorkspaceId.NotSet) return Observable.Empty<PrivatePagesChanged>().AsLiveQuery();

        return Observable.Merge(
            ObserveChanges(models.Observe<LentAndOwedBook>(book => book.Id == workspaceId)),
            ObserveChanges(models.Observe<RunRosterBook>(book => book.Id == workspaceId)),
            ObserveChanges(models.Observe<GroupSplit>(split => split.WorkspaceId == workspaceId)
                .Select(splits => splits.OrderBy(split => split.Id.Value))),
            ObserveChanges(models.Observe<LootRulesBook>(book => book.Id == workspaceId)))
            .AsLiveQuery();
    }

    // Chronicle re-deserializes the full page before filtering, even on changes outside this workspace.
    // Compare the filtered snapshots locally; the token is never derived from those snapshots.
    static IObservable<PrivatePagesChanged> ObserveChanges<T>(IObservable<IEnumerable<T>> snapshots) =>
        snapshots.Select(rows => JsonSerializer.SerializeToElement(rows))
            .DistinctUntilChanged(EqualityComparer<JsonElement>.Create(JsonElement.DeepEquals))
            .Select(_ => new PrivatePagesChanged(Guid.NewGuid()));
}
