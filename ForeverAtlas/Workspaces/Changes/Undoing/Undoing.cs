using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>
/// Undoes one recent player-entered change (ADR 0179). Nothing is deleted: the command appends the event that
/// writes the earlier authored state back, followed by <see cref="ChangeUndone"/>. It refuses when the change is
/// no longer the latest one for its goal or wanted item, so an undo never overwrites a later entry.
/// </summary>
[Command]
public record UndoChange(WorkspaceId WorkspaceId, long ChangeId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        RecentChanges? changes, GoalTree? tree, WantedList? wanted, IDecisionReads reads, TimeProvider clock)
    {
        if (tree is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));
        if (changes?.Find(ChangeId) is not { } change) return Refuse("That change is no longer in the recent changes list.");
        if (Unavailable(changes.AvailabilityOf(change, clock.GetUtcNow())) is { } unavailable) return Refuse(unavailable);

        var (compensation, problem) = change.Kind is RecentChangeKind.WantedItemAdded or RecentChangeKind.WantedItemChanged or RecentChangeKind.WantedItemRemoved
            ? await UndoWanted(change, wanted, reads)
            : UndoGoal(change, tree ?? new GoalTree(WorkspaceId, [], false));
        if (compensation is null) return Refuse(problem ?? "That change cannot be undone.");

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            [new EventForEventSourceId(WorkspaceId, compensation), new EventForEventSourceId(WorkspaceId, new ChangeUndone(ChangeId))]);
    }

    static string? Unavailable(UndoAvailability availability) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => "That change was already undone.",
        UndoAvailability.Superseded => "A later change was made to the same goal or wanted item. Undo the later change first.",
        UndoAvailability.NotSupported => "Clearing a done mark cannot be undone. Mark the goal done again instead.",
        UndoAvailability.Expired => $"Only changes from the last {RecentChanges.UndoWindow.Days} days can be undone.",
        _ => "The goal or wanted item is no longer where this change left it."
    };

    static (object? Compensation, string? Problem) UndoGoal(RecentChange change, GoalTree tree)
    {
        if (change.GoalId is not { } goalId) return (null, null);
        if (change.Kind == RecentChangeKind.GoalArchived)
        {
            var (restored, restoreProblem) = GoalRestoration.Decide(tree, goalId, change.PriorGoals, change.PriorDependents);
            return (restored, restoreProblem);
        }

        if (tree.Find(goalId) is null) return (null, "That goal is archived. Restore it first.");
        var prior = change.PriorGoals.FirstOrDefault();
        return change.Kind switch
        {
            RecentChangeKind.GoalDefined when tree.SubtreeOf(goalId).Count > 1 =>
                (null, "Sub-goals were added under this goal. Archive the goal instead."),
            RecentChangeKind.GoalDefined or RecentChangeKind.GoalRestored => (new AccountGoalArchived(goalId), null),
            RecentChangeKind.GoalRenamed when prior is not null => (new AccountGoalRenamed(goalId, prior.Name), null),
            RecentChangeKind.GoalEdited when prior is not null => (new AccountGoalEdited(goalId, prior.Target, prior.Owners, prior.Deadline), null),
            RecentChangeKind.GoalLinked when prior is not null => UndoLinks(tree, prior),
            RecentChangeKind.GoalMarkedDone => (new AccountGoalCompletionMarked(goalId, false), null),
            _ => (null, null)
        };
    }

    static (object? Compensation, string? Problem) UndoLinks(GoalTree tree, AccountGoal prior)
    {
        if (tree.LinkProblem(prior.Id, prior.ParentId, prior.DependsOn) is { } problem)
            return (null, $"The earlier links no longer fit the tree. {problem}");
        return (new AccountGoalLinked(prior.Id, prior.ParentId, prior.DependsOn), null);
    }

    async Task<(object? Compensation, string? Problem)> UndoWanted(RecentChange change, WantedList? wanted, IDecisionReads reads)
    {
        if (change is not { OwnerId: { } ownerId, ItemId: { } itemId }) return (null, null);

        var present = wanted?.Items.Any(item => item.Matches(ownerId, itemId)) == true;
        if (change.Kind == RecentChangeKind.WantedItemAdded)
        {
            if (!present) return (null, "That wanted item is no longer in this workspace.");
            return (new WantedItemRemoved(ownerId, itemId), null);
        }

        if (change.PriorWanted is not { } prior) return (null, null);
        if (change.Kind == RecentChangeKind.WantedItemChanged && !present) return (null, "That wanted item is no longer in this workspace.");
        if (wanted?.IsFullFor(ownerId, itemId) is true)
            return (null, $"Remove a wanted item first. The list holds up to {WantedList.MaximumItems} entries.");

        // The same owner rule as saving a wanted item: entries are only written for an active character of this workspace.
        var owner = (await reads.Get<CharacterDetail>(ownerId.Value)).Instance;
        if (owner is not { RetiredAt: null } || owner.WorkspaceId != WorkspaceId)
            return (null, "The owner is no longer an active character in this workspace.");
        return (new WantedItemSet(ownerId, itemId, prior.TargetCopper, prior.Note), null);
    }

    static ValidationResult Refuse(string message, string member = nameof(ChangeId)) => ValidationResult.Error(message, [member]);
}

public class UndoChangeValidator : CommandValidator<UndoChange>
{
    public UndoChangeValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.ChangeId).GreaterThanOrEqualTo(0);
    }
}

/// <summary>
/// A recent change was undone by the event appended just before this one. It marks the entry in the Recent
/// changes list; the authored state itself is carried by that compensating event.
/// </summary>
[EventType("change-undone")]
public record ChangeUndone(long ChangeId);
