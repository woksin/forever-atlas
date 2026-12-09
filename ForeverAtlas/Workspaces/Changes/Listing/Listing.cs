using System.Reactive.Linq;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.Listing;

/// <summary>
/// One row of the Recent changes list: what changed, when, and whether it can be undone now. Names of characters
/// and items are resolved by the screen from the roster and the observed catalog. <see cref="StreamId"/> is set for
/// a change recorded on a stream of its own (ADR 0202) and is what the undo command needs to find it;
/// <see cref="Label"/> describes the change, for example a block title, raid name or place note zone.
/// <see cref="Change"/> is the stable key of a change contributed by a slice's own history; the screen describes such a
/// row by it, and a row without one by its <see cref="Kind"/>.
/// </summary>
[ReadModel]
public record RecentChangeRow(
    long Id,
    WorkspaceId WorkspaceId,
    DateTimeOffset At,
    RecentChangeKind Kind,
    AccountGoalId? GoalId,
    string? GoalName,
    string? PriorGoalName,
    int GoalCount,
    CharacterId? OwnerId,
    int? ItemId,
    UndoAvailability Undo,
    long? UndoOf,
    Guid? CorrelationId,
    Guid? StreamId = null,
    string? Label = null,
    CharacterId? OtherCharacterId = null,
    SourcedSection? PinnedSection = null,
    string? Change = null)
{
    /// <summary>Rows listed at most. The workspace stream keeps 50 entries and every other stream 10; the newest win.</summary>
    public const int MaximumRows = 100;

    /// <summary>The changes inside the undo window, newest first.</summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="sources">The slices' own histories; they are the only source of the list.</param>
    /// <returns>The changes inside the undo window.</returns>
    public static ISubject<IEnumerable<RecentChangeRow>> RecentChangesInWorkspace(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, IInstancesOf<IRecentChangeSource>? sources = null)
    {
        IRecentChangeSource[] contributing = [.. sources?.AsEnumerable() ?? []];
        IObservable<IEnumerable<ContributedChange>> contributed = contributing.Length == 0
            ? Observable.Return(Enumerable.Empty<ContributedChange>())
            : Observable.CombineLatest(contributing.Select(source =>
                    source.Observe(workspaceId, models).Select(list => list.Select(change => RecentChangeWindow.InLane(source, change)))))
                .Select(lists => lists.SelectMany(list => list));
        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(contents => contents.Id == workspaceId),
            contributed,
            (contents, added) => RecentChangeWindow.Rows(workspaceId, added, contents.FirstOrDefault(), clock.GetUtcNow()))
            .AsLiveQuery();
    }
}
