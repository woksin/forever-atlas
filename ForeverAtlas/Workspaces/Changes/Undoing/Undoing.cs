using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using ForeverAtlas.Characters.Identity;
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
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

/// <summary>
/// Undoes one recent player-entered change (ADR 0179). Nothing is deleted: the command appends the event that
/// writes the earlier authored state back, followed by <see cref="ChangeUndone"/>. It refuses whenever the earlier
/// state cannot be put back exactly: a later change touched a goal or wanted item involved, a link cannot be
/// recovered, or a linked gold goal or collection target is gone. Nothing is reconstructed partially.
/// A change recorded on a stream of its own (ADR 0202) is named with <see cref="StreamId"/>, as its row in the
/// Recent changes list gives it; its compensating event and <see cref="StreamChangeUndone"/> go to that stream.
/// </summary>
[Command]
public record UndoChange(WorkspaceId WorkspaceId, long ChangeId, Guid? StreamId = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        RecentChanges? changes, GoalTree? tree, WantedList? wanted, GoldGoalBook? goldGoals, CollectionGoalBook? collections,
        WorkspaceContents? workspace, IDecisionReads reads, IReadModels models, TimeProvider clock, IEventLog? log = null, IEventTypes? eventTypes = null)
    {
        if (tree is { IsDeleted: true } || workspace is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));
        if (StreamId is { } streamId) return await UndoOnStream(streamId, workspace, reads, models, clock.GetUtcNow(), log, eventTypes);
        if (changes?.Find(ChangeId) is not { } change) return Refuse("That change is no longer in the recent changes list.");
        if (change.BulkGroupId is not null) return Refuse("Undo the whole bulk edit from Recent changes.");
        if (change.Bulk is { } bulk)
            return await new UndoChanges(WorkspaceId, [], bulk.StreamIds).DecideGroup(
                changes, tree, wanted, goldGoals, collections, workspace, reads, models, clock, change, log, eventTypes);
        var notes = await WorkspaceNoteUndo.ReadIfNeeded(change.IsNote, workspace, WorkspaceId, reads,
            journalNeeded: change.JournalNote is not null, withReflection: change.Reflection is not null);
        var (compensation, problem) = await Decide(
            WorkspaceId, changes, change, tree, wanted, goldGoals, collections, workspace?.IdentityRoutes ?? [],
            async id => (await reads.Get<CharacterDetail>(id)).Instance, clock.GetUtcNow(), notes);
        if (compensation is null) return Refuse(problem?.Message ?? "That change cannot be undone.", reasonDetail: problem?.Code);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            new EventForEventSourceId(WorkspaceId, compensation),
            .. Companions(WorkspaceId, compensation),
            new EventForEventSourceId(WorkspaceId, new ChangeUndone(ChangeId))
        ]);
    }

    /// <summary>
    /// The events a compensating event on the workspace stream needs on other streams. Undoing a link releases the
    /// alias on its own stream, as <c>UnlinkCharacterIdentities</c> does.
    /// </summary>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="compensation">The compensating event decided for the workspace stream.</param>
    /// <returns>The events for other streams; none for most changes.</returns>
    internal static IEnumerable<EventForEventSourceId> Companions(WorkspaceId workspaceId, object compensation) =>
        compensation is CharacterIdentitiesUnlinked unlinked
            ? [new(unlinked.AliasCharacterId, new CharacterIdentityReleased(workspaceId, unlinked.KeptCharacterId))]
            : [];

    async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> UndoOnStream(
        Guid streamId, WorkspaceContents? workspace, IDecisionReads reads, IReadModels models, DateTimeOffset now, IEventLog? log, IEventTypes? eventTypes)
    {
        if (workspace is null) return Refuse("Choose an active workspace.", nameof(WorkspaceId));

        var undoReads = new UndoReads(WorkspaceId, workspace, reads, models, log, eventTypes);
        if (await undoReads.Journal(streamId) is not { } journal || !RecentChangeRow.BelongsTo(journal, WorkspaceId, workspace) ||
            journal.Find(ChangeId) is not { } change)
        {
            return Refuse("That change is no longer in the recent changes list.");
        }

        if (change.BulkGroupId is not null) return Refuse("Undo the whole bulk edit from Recent changes.");
        var (compensation, problem) = await StreamUndo.Decide(journal, change, undoReads, now);
        if (compensation is null) return Refuse(problem?.Message ?? "That change cannot be undone.", reasonDetail: problem?.Code);

        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            [new EventForEventSourceId(journal.Id, compensation), new EventForEventSourceId(journal.Id, new StreamChangeUndone(ChangeId))]);
    }

    /// <summary>
    /// The compensating event for one change against the given state, or the reason it is refused. Undoing a group
    /// (ADR 0189) asks this for each change in turn, against the state the earlier compensations would leave.
    /// </summary>
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        WorkspaceId workspaceId, RecentChanges changes, RecentChange change, GoalTree? tree, WantedList? wanted,
        GoldGoalBook? goldGoals, CollectionGoalBook? collections, IEnumerable<CharacterIdentityRoute> routes,
        Func<Guid, Task<CharacterDetail?>> character, DateTimeOffset now, WorkspaceNoteUndo? notes = null)
    {
        var availability = changes.AvailabilityOf(change, now);
        if (Unavailable(availability, change.IsNote) is { } unavailable) return (null, unavailable);
        if (change.IsNote) return WorkspaceNoteUndo.Decide(notes, change, tree);
        if (change.Substitution is { } substitution)
            return (substitution.Before is { } before ? new ConsumableGroupSaved(workspaceId, before)
                : new ConsumableGroupRemoved(workspaceId, substitution.Id), null);
        if (change.Gold is not null || change.Collection is not null)
            return await WorkspaceGoalUndo.Decide(workspaceId, change, tree, goldGoals, collections, character);

        var (compensation, problem) = change.Kind is RecentChangeKind.WantedItemAdded or RecentChangeKind.WantedItemChanged or RecentChangeKind.WantedItemRemoved
            ? await UndoWanted(workspaceId, change, wanted, character)
            : change.Kind == RecentChangeKind.CharacterLinked ? UndoLink(change, routes)
            : UndoGoal(change, tree ?? new GoalTree(workspaceId, [], false), target => EditAccountGoal.HasLinkedTarget(target, goldGoals, collections));
        return compensation is null ? (null, new UndoProblem(problem ?? "That change cannot be undone.")) : (compensation, null);
    }

    static UndoProblem? Unavailable(UndoAvailability availability, bool isNote) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => new("That change was already undone."),
        UndoAvailability.Superseded => isNote ? UndoProblem.Superseded : new("A later change was made to a goal or wanted item this change involves. Undo the later change first."),
        UndoAvailability.NotSupported => new("This kind of change cannot be undone here. Make the change by hand instead."),
        UndoAvailability.Expired => new($"Only changes from the last {RecentChanges.UndoWindow.Days} days can be undone."),
        _ => isNote ? UndoProblem.StateChanged : new("The goal or wanted item is no longer where this change left it.")
    };

    // The link is undone only while it stands as this change made it. What imports recorded on the kept character
    // while it stood stays there, as with UnlinkCharacterIdentities: observations are never undone.
    static (object? Compensation, string? Problem) UndoLink(RecentChange change, IEnumerable<CharacterIdentityRoute> routes)
    {
        if (change is not { OwnerId: { } alias, OtherCharacterId: { } kept }) return (null, null);

        return routes.Any(route => route.AliasCharacterId == alias.Value && route.KeptCharacterId == kept.Value)
            ? (new CharacterIdentitiesUnlinked(kept, alias), null)
            : (null, "That link no longer stands.");
    }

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

    static async Task<(object? Compensation, string? Problem)> UndoWanted(WorkspaceId workspaceId, RecentChange change, WantedList? wanted, Func<Guid, Task<CharacterDetail?>> character)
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
        var owner = await character(ownerId.Value);
        if (owner is not { RetiredAt: null } || owner.WorkspaceId != workspaceId)
            return (null, "The owner is no longer an active character in this workspace.");
        return (new WantedItemSet(ownerId, itemId, prior.TargetCopper, prior.Note), null);
    }

    static ValidationResult Refuse(string message, string member = nameof(ChangeId), string? reasonDetail = null) =>
        ValidationResult.Error(message, [member], reasonDetail: reasonDetail);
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
