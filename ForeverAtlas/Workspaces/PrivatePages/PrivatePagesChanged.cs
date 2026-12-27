using System.Reactive.Linq;
using System.Text.Json;
using ForeverAtlas.Agenda.LentAndOwed.Listing;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.LootRules.Listing;
using ForeverAtlas.Groups.NightPicker.Listing;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.SupplyDrives.Listing;

namespace ForeverAtlas.Workspaces.PrivatePages;

[ReadModel]
public record PrivatePagesChanged(Guid Token)
{
    // No LocalOperation: the signal carries no private content. The pages still read through their protected queries.
    public static ISubject<PrivatePagesChanged> PrivatePagesChangedInWorkspace(WorkspaceId workspaceId, IReadModels models, CouncilProfileChanges councilProfiles, ILogger<PrivatePagesChanged> logger)
    {
        if (workspaceId == WorkspaceId.NotSet) return Observable.Empty<PrivatePagesChanged>().AsLiveQuery();

        return Observable.Merge(
            ObserveChanges(() => models.Observe<LentAndOwedBook>(book => book.Id == workspaceId), logger),
            ObserveChanges(() => models.Observe<RunRosterBook>(book => book.Id == workspaceId), logger),
            ObserveChanges(() => models.Observe<GroupSplit>(split => split.WorkspaceId == workspaceId)
                .Select(splits => splits.OrderBy(split => split.Id.Value)), logger),
            ObserveChanges(() => models.Observe<LootRulesBook>(book => book.Id == workspaceId), logger),
            ObserveChanges(() => models.Observe<SupplyDriveBook>(book => book.Id == workspaceId), logger),
            ObserveChanges(() => models.Observe<RaidNightPollBook>(book => book.Id == workspaceId), logger),
            councilProfiles.In(workspaceId.Value).Select(_ => new PrivatePagesChanged(Guid.NewGuid())))
            .AsLiveQuery();
    }

    // Chronicle re-deserializes the full page before filtering, even on changes outside this workspace.
    // Compare the filtered snapshots locally; the token is never derived from those snapshots.
    static IObservable<PrivatePagesChanged> ObserveChanges<T>(Func<IObservable<IEnumerable<T>>> observe, ILogger<PrivatePagesChanged> logger) =>
        Observable.Defer(observe)
            .Select(rows => JsonSerializer.SerializeToElement(rows))
            .DistinctUntilChanged(EqualityComparer<JsonElement>.Create(JsonElement.DeepEquals))
            .Select(_ => new PrivatePagesChanged(Guid.NewGuid()))
            .Catch((Exception _) =>
            {
                logger.LogWarning("Private page change observation stopped for {ReadModel}", typeof(T).Name);
                return Observable.Empty<PrivatePagesChanged>();
            });
}
