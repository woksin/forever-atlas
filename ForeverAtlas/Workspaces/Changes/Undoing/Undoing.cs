using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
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
/// writes the earlier authored state back, followed by <see cref="ChangeUndone"/>. It refuses whenever the earlier
/// state cannot be put back exactly: a later change touched a goal or wanted item involved, a link cannot be
/// recovered, or a linked gold goal or collection target is gone. Nothing is reconstructed partially.
/// </summary>
[Command]
public record UndoChange(WorkspaceId WorkspaceId, long ChangeId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        RecentChanges? changes, GoalTree? tree, WantedList? wanted, GoldGoalBook? goldGoals, CollectionGoalBook? collections,
        IDecisionReads reads, TimeProvider clock)
    {
        if (tree is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));
        if (changes?.Find(ChangeId) is not { } change) return Refuse("That change is no longer in the recent changes list.");
        var (compensation, problem) = await Decide(WorkspaceId, changes, change, tree, wanted, goldGoals, collections, reads, clock.GetUtcNow());
        if (compensation is null) return Refuse(problem ?? "That change cannot be undone.");

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            [new EventForEventSourceId(WorkspaceId, compensation), new EventForEventSourceId(WorkspaceId, new ChangeUndone(ChangeId))]);
    }

    /// <summary>
    /// The compensating event for one change against the given state, or the reason it is refused. Undoing a group
    /// (ADR 0189) asks this for each change in turn, against the state the earlier compensations would leave.
    /// </summary>
    internal static async Task<(object? Compensation, string? Problem)> Decide(
        WorkspaceId workspaceId, RecentChanges changes, RecentChange change, GoalTree? tree, WantedList? wanted,
        GoldGoalBook? goldGoals, CollectionGoalBook? collections, IDecisionReads reads, DateTimeOffset now)
    {
        if (Unavailable(changes.AvailabilityOf(change, now)) is { } unavailable) return (null, unavailable);

        var (compensation, problem) = change.Kind is RecentChangeKind.WantedItemAdded or RecentChangeKind.WantedItemChanged or RecentChangeKind.WantedItemRemoved
            ? await UndoWanted(workspaceId, change, wanted, reads)
            : UndoGoal(change, tree ?? new GoalTree(workspaceId, [], false), target => EditAccountGoal.HasLinkedTarget(target, goldGoals, collections));
        return compensation is null ? (null, problem ?? "That change cannot be undone.") : (compensation, null);
    }

    static string? Unavailable(UndoAvailability availability) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => "That change was already undone.",
        UndoAvailability.Superseded => "A later change was made to a goal or wanted item this change involves. Undo the later change first.",
        UndoAvailability.NotSupported => "This kind of change cannot be undone here. Make the change by hand instead.",
        UndoAvailability.Expired => $"Only changes from the last {RecentChanges.UndoWindow.Days} days can be undone.",
        _ => "The goal or wanted item is no longer where this change left it."
    };

    static (object? Compensation, string? Problem) UndoGoal(RecentChange change, GoalTree tree, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (change.GoalId is not { } goalId) return (null, null);
        if (change.Kind == RecentChangeKind.GoalArchived) return UndoArchive(change, goalId, tree, hasLinkedTarget);

        if (tree.Find(goalId) is not { } current) return (null, "That goal is archived. Restore it first.");
        var prior = change.PriorGoals.FirstOrDefault();
        return change.Kind switch
        {
            RecentChangeKind.GoalDefined when !tree.StandsAlone(goalId) =>
                (null, "Sub-goals or dependencies were added to this goal. Archive the goal instead."),
            RecentChangeKind.GoalDefined => (new AccountGoalArchived(goalId), null),
            RecentChangeKind.GoalRenamed when prior is not null => (new AccountGoalRenamed(goalId, prior.Name), null),
            RecentChangeKind.GoalEdited when prior is not null => UndoEdit(current, prior, hasLinkedTarget),
            RecentChangeKind.GoalLinked when prior is not null => UndoLinks(tree, prior),
            RecentChangeKind.GoalMarkedDone => (new AccountGoalCompletionMarked(goalId, false), null),
            _ => (null, null)
        };
    }

    // A restored goal must still measure something the workspace holds, or the next export could not be imported.
    static (object? Compensation, string? Problem) UndoArchive(
        RecentChange change, AccountGoalId goalId, GoalTree tree, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (change.PriorGoals.FirstOrDefault(goal => !hasLinkedTarget(goal.Target)) is { } orphan)
            return (null, $"“{orphan.Name}” is linked to a gold goal or collection target that is closed or no longer in this workspace. It cannot be restored; define the goal again instead.");

        var (restored, problem) = GoalRestoration.Decide(tree, goalId, change.PriorGoals, change.PriorDependents);
        return (restored, problem);
    }

    // The deadline is not written: an edit that changed it is not undoable, so the deadline revision stays as it is.
    static (object? Compensation, string? Problem) UndoEdit(AccountGoal current, AccountGoal prior, Func<GoalTarget, bool> hasLinkedTarget)
    {
        if (current.Deadline != prior.Deadline) return (null, "The deadline changed with this edit. Edit the goal to set it back.");
        if (!hasLinkedTarget(prior.Target))
            return (null, "The earlier target is linked to a gold goal or collection target that is closed or no longer in this workspace. Edit the goal instead.");
        return (new AccountGoalEditUndone(prior.Id, prior.Target, prior.Owners, prior.LastEditedAt), null);
    }

    static (object? Compensation, string? Problem) UndoLinks(GoalTree tree, AccountGoal prior)
    {
        if (tree.LinkProblem(prior.Id, prior.ParentId, prior.DependsOn) is { } problem)
            return (null, $"The earlier links no longer fit the tree. {problem}");
        return (new AccountGoalLinked(prior.Id, prior.ParentId, prior.DependsOn), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoWanted(WorkspaceId workspaceId, RecentChange change, WantedList? wanted, IDecisionReads reads)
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
        if (owner is not { RetiredAt: null } || owner.WorkspaceId != workspaceId)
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
