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
    public static ISubject<PrivatePagesChanged> PrivatePagesChangedInWorkspace(WorkspaceId workspaceId, IReadModels models, CouncilProfileChanges councilProfiles, ILogger<PrivatePagesChanged> logger, TimeProvider clock)
    {
        if (workspaceId == WorkspaceId.NotSet) return Observable.Empty<PrivatePagesChanged>().AsLiveQuery();

        return Observable.Merge(
            ObserveChanges(() => models.Observe<LentAndOwedBook>(book => book.Id == workspaceId), logger, clock),
            ObserveChanges(() => models.Observe<RunRosterBook>(book => book.Id == workspaceId), logger, clock),
            ObserveChanges(() => models.Observe<GroupSplit>(split => split.WorkspaceId == workspaceId)
                .Select(splits => splits.OrderBy(split => split.Id.Value)), logger, clock),
            ObserveChanges(() => models.Observe<LootRulesBook>(book => book.Id == workspaceId), logger, clock),
            ObserveChanges(() => models.Observe<SupplyDriveBook>(book => book.Id == workspaceId), logger, clock),
            ObserveChanges(() => models.Observe<RaidNightPollBook>(book => book.Id == workspaceId), logger, clock),
            councilProfiles.In(workspaceId.Value).Select(_ => new PrivatePagesChanged(Guid.NewGuid())))
            .AsLiveQuery();
    }

    // Chronicle re-deserializes the full page before filtering, even on changes outside this workspace.
    // Compare the filtered snapshots locally; the token is never derived from those snapshots.
    // Observing starts again after a failure; comparing across attempts gives a token for a change made in between.
    static IObservable<PrivatePagesChanged> ObserveChanges<T>(Func<IObservable<IEnumerable<T>>> observe, ILogger<PrivatePagesChanged> logger, TimeProvider clock) =>
        Observable.Defer(observe)
            .Select(rows => JsonSerializer.SerializeToElement(rows))
            .RetryWhen(failures => failures.SelectMany((_, failure) =>
            {
                var wait = WaitAfter(failure);
                logger.LogWarning("Private page change observation failed for {ReadModel}; it starts again in {Wait}", typeof(T).Name, wait);
                return Observable.FromAsync(cancellation => Task.Delay(wait, clock, cancellation));
            }))
            .DistinctUntilChanged(EqualityComparer<JsonElement>.Create(JsonElement.DeepEquals))
            .Select(_ => new PrivatePagesChanged(Guid.NewGuid()));

    static TimeSpan WaitAfter(int earlierFailures) => TimeSpan.FromSeconds(Math.Min(300, 5 * Math.Pow(2, Math.Min(earlierFailures, 10))));
}
