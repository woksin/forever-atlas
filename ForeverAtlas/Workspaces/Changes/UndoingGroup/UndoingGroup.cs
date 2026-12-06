using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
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
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.UndoingGroup;

/// <summary>
/// Undoes several recent changes as one step (ADR 0189), which is how a bulk edit gets its single Undo. The changes
/// are undone newest first. Each one is decided with the same rules as <see cref="UndoChange"/>, against the state
/// the previous compensations would leave. If any is refused, nothing is appended. A recorded bulk edit resolves its
/// members from the journals and appends <see cref="BulkEditUndone"/> with their compensations and undo markers.
/// Changes recorded on streams of their own (ADR 0202) are looked up on the streams named in
/// <see cref="StreamIds"/>, as their rows in the Recent changes list give them; a group may mix both.
/// </summary>
[Command]
public record UndoChanges(WorkspaceId WorkspaceId, long[] ChangeIds, Guid[]? StreamIds = null) : ICanProvideEventSourceId
{
    /// <summary>
    /// Each undo adds one entry to the recent changes and can push the oldest one out. With at most half the list in a
    /// group, the newest changes can always be undone together before any of them is pushed out.
    /// </summary>
    public const int MaximumChanges = RecentChanges.MaximumEntries / 2;

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        RecentChanges? changes, GoalTree? tree, WantedList? wanted, GoldGoalBook? goldGoals, CollectionGoalBook? collections,
        WorkspaceContents? workspace, IDecisionReads reads, IReadModels models, TimeProvider clock, IEventLog? log = null, IEventTypes? eventTypes = null) =>
        DecideGroup(changes, tree, wanted, goldGoals, collections, workspace, reads, models, clock, log: log, eventTypes: eventTypes);

    internal async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> DecideGroup(
        RecentChanges? changes, GoalTree? tree, WantedList? wanted, GoldGoalBook? goldGoals, CollectionGoalBook? collections,
        WorkspaceContents? workspace, IDecisionReads reads, IReadModels models, TimeProvider clock, RecentChange? marker = null,
        IEventLog? log = null, IEventTypes? eventTypes = null)
    {
        if (tree is { IsDeleted: true } || workspace is { IsDeleted: true }) return Refuse("Choose an active workspace.", nameof(WorkspaceId));

        var undoReads = workspace is null ? null : new UndoReads(WorkspaceId, workspace, reads, models, log, eventTypes);
        var journals = undoReads is null ? [] : await Journals(undoReads);

        if (marker is null && ChangeIds is [var single] && changes?.Find(single) is { Bulk: { } saved } found)
            return await new UndoChanges(WorkspaceId, [], saved.StreamIds).DecideGroup(changes, tree, wanted, goldGoals, collections, workspace, reads, models, clock, found, log, eventTypes);
        var workspaceEntries = changes?.Entries ?? [];
        var streamEntries = journals.Values.SelectMany(journal => journal.Entries).ToArray();
        long[] ids = [.. ChangeIds.Distinct().OrderByDescending(id => id)];
        if (marker?.Bulk is { } group)
        {
            if (workspace is not { IsDeleted: false } || marker.Undone || clock.GetUtcNow() - marker.At > RecentChanges.UndoWindow)
                return Refuse("This bulk edit can no longer be undone.");
            ids = [.. workspaceEntries.Where(entry => entry.BulkGroupId == group.GroupId).Select(entry => entry.Id)
                .Concat(streamEntries.Where(entry => entry.BulkGroupId == group.GroupId).Select(entry => entry.Id)).OrderDescending()];
            if (ids.Length != group.ChangeCount) return Refuse("The entire bulk edit is no longer in the recent changes list. Nothing was undone.");
        }
        else if (workspaceEntries.Any(entry => ids.Contains(entry.Id) && (entry.Bulk is not null || entry.BulkGroupId is not null)) ||
                 streamEntries.Any(entry => ids.Contains(entry.Id) && entry.BulkGroupId is not null))
        {
            return Refuse("Undo the whole bulk edit from Recent changes.");
        }
        if (ids.Length == 0) return Refuse("Choose at least one recent change.");
        if (ids.Any(id => changes?.Find(id) is null && !journals.Values.Any(candidate => candidate.Find(id) is not null)))
            return Refuse("One of those changes is no longer in the recent changes list. Nothing was undone.");

        var now = clock.GetUtcNow();
        var notes = await WorkspaceNoteUndo.ReadIfNeeded(ids.Any(id => changes?.Find(id)?.IsNote == true), workspace, WorkspaceId, reads,
            journalNeeded: ids.Any(id => changes?.Find(id)?.JournalNote is not null),
            withReflection: ids.Any(id => changes?.Find(id)?.Reflection is not null));
        var state = new Simulated(
            changes ?? new RecentChanges(WorkspaceId, [], [], []), tree ?? new GoalTree(WorkspaceId, [], false), wanted, workspace?.IdentityRoutes ?? [], notes, goldGoals, collections);
        var sequence = (ulong)(changes?.Entries ?? []).Select(entry => entry.Id)
            .Concat(journals.Values.SelectMany(candidate => candidate.Entries.Select(entry => entry.Id))).Max();
        var events = new List<EventForEventSourceId>();

        // Characters are read through the group's reads when there are any, so an archive or link undone earlier
        // in the group is seen by a later undo that needs the character active.
        Func<Guid, Task<CharacterDetail?>> character = undoReads is null
            ? async id => (await reads.Get<CharacterDetail>(id)).Instance
            : undoReads.Character;
        foreach (var id in ids)
        {
            // Each undo adds an entry, which can push the oldest one out. A change that would be gone before its turn is not guessed at.
            if (state.Changes.Find(id) is { } change)
            {
                var (compensation, problem) = await UndoChange.Decide(
                    WorkspaceId, state.Changes, change, state.Tree, state.Wanted, state.Gold, state.Collections, state.Routes, character, now, state.Notes);
                if (compensation is null) return Refuse($"Nothing was undone. {problem?.Message}", reasonDetail: problem?.Code);

                var undone = new ChangeUndone(change.Id);
                state = state.After(compensation, Context(WorkspaceId, ++sequence, now)).After(undone, Context(WorkspaceId, ++sequence, now));
                events.Add(new(WorkspaceId, compensation));
                events.AddRange(UndoChange.Companions(WorkspaceId, compensation));

                // The alias of an undone link is released on its own stream; later decisions see it active again.
                if (undoReads is not null && compensation is CharacterIdentitiesUnlinked unlinked)
                    await undoReads.Apply(unlinked.AliasCharacterId.Value, new CharacterIdentityReleased(WorkspaceId, unlinked.KeptCharacterId));

                events.Add(new(WorkspaceId, undone));
            }
            else if (undoReads is not null && journals.Values.FirstOrDefault(candidate => candidate.Find(id) is not null) is { } journal)
            {
                var (compensation, problem) = await StreamUndo.Decide(journal, journal.Find(id)!, undoReads, now);
                if (compensation is null) return Refuse($"Nothing was undone. {problem?.Message}", reasonDetail: problem?.Code);

                var undone = new StreamChangeUndone(id);
                journals[journal.Id.Value] = journal.After(compensation, Context(journal.Id, ++sequence, now))
                    ?.After(undone, Context(journal.Id, ++sequence, now)) ?? journal;
                await undoReads.Apply(journal.Id.Value, compensation);
                events.Add(new(journal.Id, compensation));
                events.Add(new(journal.Id, undone));
            }
            else
            {
                return Refuse("Nothing was undone. These changes are too old to undo together; undo them one by one under Recent changes.");
            }
        }

        if (marker is not null) events.Add(new(WorkspaceId, new BulkEditUndone(marker.Id)));
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(events);
    }

    // The journals of the named streams that belong to this workspace; any other stream is ignored.
    async Task<Dictionary<Guid, StreamChanges>> Journals(UndoReads reads)
    {
        var journals = new Dictionary<Guid, StreamChanges>();
        foreach (var streamId in (StreamIds ?? []).Distinct())
        {
            if (await reads.Journal(streamId) is { } found && RecentChangeRow.BelongsTo(found, WorkspaceId, reads.Workspace))
                journals[streamId] = found;
        }

        return journals;
    }

    // Only the order of the sequence numbers matters here; the real ones are assigned when the events are appended.
    static EventContext Context(EventSourceId stream, ulong sequence, DateTimeOffset now) =>
        EventContext.EmptyWithEventSourceId(stream) with { SequenceNumber = sequence, Occurred = now };

    static ValidationResult Refuse(string message, string member = nameof(ChangeIds), string? reasonDetail = null) =>
        ValidationResult.Error(message, [member], reasonDetail: reasonDetail);

    /// <summary>
    /// The decision state as it will be once the events decided so far are appended. It is folded with the read
    /// models' own reducers, so the simulation cannot drift from what the append produces.
    /// </summary>
    record Simulated(RecentChanges Changes, GoalTree Tree, WantedList? Wanted, IEnumerable<CharacterIdentityRoute> Routes, WorkspaceNoteUndo? Notes, GoldGoalBook? Gold, CollectionGoalBook? Collections)
    {
        internal Simulated After(object appended, EventContext context) => appended switch
        {
            AccountGoalArchived archived => this with { Changes = RecentChanges.Reduce(archived, Changes, context), Tree = GoalTree.Reduce(archived, Tree, context) },
            AccountGoalRenamed renamed => this with { Changes = RecentChanges.Reduce(renamed, Changes, context), Tree = GoalTree.Reduce(renamed, Tree, context) },
            AccountGoalEditUndone edit => this with { Changes = RecentChanges.Reduce(edit, Changes, context), Tree = GoalTree.Reduce(edit, Tree, context) },
            AccountGoalLinked linked => this with { Changes = RecentChanges.Reduce(linked, Changes, context), Tree = GoalTree.Reduce(linked, Tree, context) },
            AccountGoalCompletionMarked marked => this with { Changes = RecentChanges.Reduce(marked, Changes, context), Tree = GoalTree.Reduce(marked, Tree, context) },
            AccountGoalsRestored restored => this with { Changes = RecentChanges.Reduce(restored, Changes, context), Tree = GoalTree.Reduce(restored, Tree, context) },
            WantedItemSet set => this with { Changes = RecentChanges.Reduce(set, Changes, context), Wanted = WantedList.Reduce(set, Wanted, context) },
            WantedItemRemoved removed => this with { Changes = RecentChanges.Reduce(removed, Changes, context), Wanted = WantedList.Reduce(removed, Wanted) },
            CharacterIdentitiesUnlinked unlinked => this with
            {
                Changes = RecentChanges.Reduce(unlinked, Changes, context),
                Routes = [.. Routes.Where(route => route.AliasCharacterId != unlinked.AliasCharacterId.Value)]
            },
            ChangeUndone undone => this with { Changes = RecentChanges.Reduce(undone, Changes, context) },
            GoldGoalRestored gold => this with { Changes = RecentChanges.Reduce(gold, Changes, context), Gold = GoldGoalBook.Reduce(gold, Gold, context) },
            CollectionGoalRestored collection => this with { Changes = RecentChanges.Reduce(collection, Changes, context), Collections = CollectionGoalBook.Reduce(collection, Collections, context) },
            ConsumableGroupSaved saved => this with { Changes = RecentChanges.Reduce(saved, Changes, context) },
            ConsumableGroupRemoved removed => this with { Changes = RecentChanges.Reduce(removed, Changes, context) },
            _ => AfterNote(appended, context)
        };

        Simulated AfterNote(object appended, EventContext context) => appended switch
        {
            JournalNoteDeleted deleted => this with { Changes = RecentChanges.Reduce(deleted, Changes, context), Notes = Notes?.After(deleted) },
            JournalNoteRestored restored => this with { Changes = RecentChanges.Reduce(restored, Changes, context), Notes = Notes?.After(restored, context) },
            PlaceNoteRemoved removed => this with { Changes = RecentChanges.Reduce(removed, Changes, context), Notes = Notes?.After(removed) },
            PlaceNoteRestored restored => this with { Changes = RecentChanges.Reduce(restored, Changes, context), Notes = Notes?.After(restored, context) },
            PvpBonusWeekNoteSet set => this with { Changes = RecentChanges.Reduce(set, Changes, context), Notes = Notes?.After(set, context) },
            WeeklyReflectionSaved reflection => this with { Changes = RecentChanges.Reduce(reflection, Changes, context), Notes = Notes?.After(reflection, context) },
            _ => throw new InvalidOperationException($"No simulation for {appended.GetType().Name}.")
        };
    }
}

public class UndoChangesValidator : CommandValidator<UndoChanges>
{
    public UndoChangesValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.StreamIds)
            .Must(ids => ids is null || ids.Length <= UndoChanges.MaximumChanges)
            .WithMessage($"Name at most {UndoChanges.MaximumChanges} streams.");
        RuleFor(command => command.ChangeIds)
            .Must(ids => ids is { Length: > 0 and <= UndoChanges.MaximumChanges } && ids.All(id => id >= 0) && ids.Distinct().Count() == ids.Length)
            .WithMessage($"Choose between 1 and {UndoChanges.MaximumChanges} recent changes, each once.");
    }
}
