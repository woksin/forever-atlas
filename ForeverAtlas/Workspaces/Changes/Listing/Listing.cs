using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Changes.Listing;

/// <summary>The affected note and its exact before/after state. Null means there was no note.</summary>
public record PlaceNoteChange(PlaceNoteId Id, PlaceNote? Before, PlaceNote? After);

/// <summary>The exact before/after state of the workspace's singleton bonus-week note.</summary>
public record PvpBonusWeekNoteChange(PvpBonusWeekNote? Before, PvpBonusWeekNote? After);

/// <summary>
/// One player-entered change with the authored state it replaced. <see cref="Id"/> is the sequence number of the
/// event that made the change. The prior state is what an undo writes back; it is never an observation.
/// <see cref="Touches"/> names every goal or wanted item whose state or links the change (and so its inverse)
/// involves; a later change touching any of them makes this one stale. <see cref="CorrelationId"/> is the correlation
/// of the command that appended the event, so a screen can find the changes its own commands made (ADR 0189); it is
/// missing on entries recorded before it was kept. A character link entry (ADR 0202) has the alias as
/// <see cref="OwnerId"/> and the kept character as <see cref="OtherCharacterId"/>.
/// </summary>
public record RecentChange(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    string[] Touches,
    AccountGoalId? GoalId,
    string? GoalName,
    CharacterId? OwnerId,
    int? ItemId,
    AccountGoal[] PriorGoals,
    AccountGoal[] PriorDependents,
    WantedItem? PriorWanted,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    CharacterId? OtherCharacterId = null,
    PlaceNoteChange? PlaceNote = null,
    PvpBonusWeekNoteChange? BonusWeekNote = null,
    GoldGoalChange? Gold = null,
    CollectionTargetChange? Collection = null,
    Guid? BulkGroupId = null,
    BulkEditRecorded? Bulk = null,
    JournalNoteChange? JournalNote = null,
    WeeklyReflectionChange? Reflection = null,
    ConsumableGroupChange? Substitution = null)
{
    internal bool IsNote => PlaceNote is not null || BonusWeekNote is not null || JournalNote is not null || Reflection is not null;

    internal string? NoteLabel => (PlaceNote?.After ?? PlaceNote?.Before)?.Details.Zone.Value ?? Reflection?.WeekStart ?? (Substitution?.After ?? Substitution?.Before)?.Name;
}

/// <summary>
/// The latest player-entered changes on the workspace stream (ADR 0179): goals, wanted items, character links,
/// character journal notes, place notes, the PvP bonus-week note and weekly reflections. Changes on other streams are kept per stream by <see cref="StreamChanges"/>
/// (ADR 0202). This journal keeps its own copy of the authored state needed to record the state before the change.
/// </summary>
[ReadModel]
public partial record RecentChanges(WorkspaceId Id, RecentChange[] Entries, AccountGoal[] Goals, WantedItem[] Wanted,
    PlaceNoteBook? PlaceNotes = null, PvpBonusWeekNote? BonusWeekNote = null,
    GoldGoalBook? GoldGoals = null, CollectionGoalBook? CollectionGoals = null, JournalNoteBook? JournalNotes = null, WeeklyReflectionBook? Reflections = null,
    ConsumableGroupBook? ConsumableGroups = null)
{
    public const int MaximumEntries = 50;
    public static readonly TimeSpan UndoWindow = TimeSpan.FromDays(7);

    public static RecentChanges Reduce(AccountGoalDefined defined, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Tree().Find(defined.GoalId) is not null) return state;
        return state.WithGoals(GoalTree.Reduce(defined, state.Tree(), context))
            .Add(GoalChange(context, RecentChangeKind.GoalDefined, defined.GoalId, defined.Name, [], [defined.GoalId]));
    }

    public static RecentChanges Reduce(AccountGoalRenamed renamed, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalRenamed, renamed.GoalId, tree => GoalTree.Reduce(renamed, tree, context));

    public static RecentChanges Reduce(AccountGoalEdited edited, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalEdited, edited.GoalId, tree => GoalTree.Reduce(edited, tree, context));

    public static RecentChanges Reduce(AccountGoalEditUndone undone, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalEdited, undone.GoalId, tree => GoalTree.Reduce(undone, tree, context));

    public static RecentChanges Reduce(AccountGoalLinked linked, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, RecentChangeKind.GoalLinked, linked.GoalId, tree => GoalTree.Reduce(linked, tree, context));

    public static RecentChanges Reduce(AccountGoalCompletionMarked marked, RecentChanges? current, EventContext context) =>
        GoalChanged(current, context, marked.Completed ? RecentChangeKind.GoalMarkedDone : RecentChangeKind.GoalMarkCleared, marked.GoalId,
            tree => GoalTree.Reduce(marked, tree, context));

    public static RecentChanges Reduce(AccountGoalArchived archived, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(archived.GoalId) is not { } goal) return state;

        var gone = before.SubtreeOf(archived.GoalId);
        AccountGoal[] subtree = [.. before.Goals.Where(member => gone.Contains(member.Id))];
        AccountGoal[] dependents = [.. before.Goals.Where(member => !gone.Contains(member.Id) && member.DependsOn.Any(gone.Contains))];
        return state.WithGoals(GoalTree.Reduce(archived, before, context))
            .Add(GoalChange(context, RecentChangeKind.GoalArchived, goal.Id, goal.Name, subtree, [.. gone, .. dependents.Select(dependent => dependent.Id)]) with { PriorDependents = dependents });
    }

    public static RecentChanges Reduce(AccountGoalsRestored restored, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var after = GoalTree.Reduce(restored, state.Tree(), context);
        return after.Find(restored.GoalId) is not { } goal
            ? state.WithGoals(after)
            : state.WithGoals(after).Add(GoalChange(context, RecentChangeKind.GoalRestored, goal.Id, goal.Name, [],
                [.. restored.Goals.Select(member => member.GoalId), .. restored.Dependents.Select(dependent => dependent.GoalId)]));
    }

    public static RecentChanges Reduce(WantedItemSet set, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var prior = state.Wanted.FirstOrDefault(item => item.Matches(set.OwnerId, set.ItemId));
        var kind = prior is null ? RecentChangeKind.WantedItemAdded : RecentChangeKind.WantedItemChanged;
        return (state with { Wanted = [.. state.Wanted.Where(item => !item.Matches(set.OwnerId, set.ItemId)), new(set.OwnerId, set.ItemId, set.TargetCopper, set.Note)] })
            .Add(WantedChange(context, kind, set.OwnerId, set.ItemId, prior));
    }

    public static RecentChanges Reduce(WantedItemRemoved removed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        if (state.Wanted.FirstOrDefault(item => item.Matches(removed.OwnerId, removed.ItemId)) is not { } prior) return state;
        return (state with { Wanted = [.. state.Wanted.Where(item => !item.Matches(removed.OwnerId, removed.ItemId))] })
            .Add(WantedChange(context, RecentChangeKind.WantedItemRemoved, removed.OwnerId, removed.ItemId, prior));
    }

    // Character links (ADR 0202). No copy of the links is kept: a link touches only its alias, and the undo command
    // checks the link against the workspace's own routes.
    public static RecentChanges Reduce(CharacterIdentitiesLinked linked, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).Add(LinkChange(context, RecentChangeKind.CharacterLinked, linked.AliasCharacterId, linked.KeptCharacterId));

    public static RecentChanges Reduce(CharacterIdentitiesUnlinked unlinked, RecentChanges? current, EventContext context) =>
        (current ?? Empty(context)).Add(LinkChange(context, RecentChangeKind.CharacterUnlinked, unlinked.AliasCharacterId, unlinked.KeptCharacterId));

    public static RecentChanges Reduce(PlaceNoteSaved saved, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var kind = state.PlaceNotes?.Find(saved.Id) is null ? RecentChangeKind.PlaceNoteAdded : RecentChangeKind.PlaceNoteEdited;
        return state.WithPlaceNote(saved.Id, kind, PlaceNoteBook.Reduce(saved, state.PlaceNotes, context), context);
    }

    public static RecentChanges Reduce(PlaceNoteRemoved removed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithPlaceNote(removed.Id, RecentChangeKind.PlaceNoteRemoved, PlaceNoteBook.Reduce(removed, state.PlaceNotes), context);
    }

    public static RecentChanges Reduce(PlaceNoteRestored restored, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithPlaceNote(restored.Id, RecentChangeKind.PlaceNoteRestored, PlaceNoteBook.Reduce(restored, state.PlaceNotes, context), context);
    }

    public static RecentChanges Reduce(PvpBonusWeekNoteSet set, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var after = PvpBonusWeekNote.Reduce(set, state.BonusWeekNote, context);
        if (after == state.BonusWeekNote) return state;
        return (state with { BonusWeekNote = after }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred,
            after is null ? RecentChangeKind.PvpBonusWeekNoteCleared : RecentChangeKind.PvpBonusWeekNoteSet,
            ["pvp-bonus-week-note"], null, null, null, null, [], [], null, CorrelationId: Correlation(context),
            BonusWeekNote: new(state.BonusWeekNote, after)));
    }

    RecentChanges WithPlaceNote(PlaceNoteId id, RecentChangeKind kind, PlaceNoteBook? notes, EventContext context)
    {
        var before = PlaceNotes?.Find(id);
        var after = notes?.Find(id);
        if (after == before) return this;
        return (this with { PlaceNotes = notes }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, kind, [$"place-note:{id.Value:N}"],
            null, null, null, null, [], [], null, CorrelationId: Correlation(context), PlaceNote: new(id, before, after)));
    }

    // The undo command appends this right after its compensating event, so the newest entry is that compensation.
    // It is tagged as undo-created even when adding it pushed the undone entry out of the list.
    public static RecentChanges Reduce(ChangeUndone undone, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var compensation = state.Entries.LastOrDefault() is { UndoOf: null } newest && newest.Id > undone.ChangeId ? newest : null;
        return state with
        {
            Entries =
            [
                .. state.Entries.Select(entry =>
                    entry.Id == undone.ChangeId ? entry with { Undone = true }
                    : entry.Id == compensation?.Id ? entry with { UndoOf = undone.ChangeId }
                    : entry)
            ]
        };
    }

    public static RecentChanges? Reduce(WorkspaceDeleted deleted, RecentChanges? current) => null;

    internal RecentChange? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Whether the entry can be undone now. A change is undone only while nothing it touches was changed afterwards,
    /// so an undo never overwrites something the player entered later. An undone change and the entry its undo
    /// created cancel out exactly, so neither counts as a later change. The entry an undo creates is never undoable.
    /// </summary>
    internal UndoAvailability AvailabilityOf(RecentChange change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !HasInverse(change.Kind)) return UndoAvailability.NotSupported;
        if (now - change.At > UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches.Intersect(change.Touches).Any()))
            return UndoAvailability.Superseded;
        return TargetIsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    static bool HasInverse(RecentChangeKind kind) =>
        kind is not (RecentChangeKind.GoalMarkCleared or RecentChangeKind.GoalRestored or RecentChangeKind.GoalDeadlineChanged
            or RecentChangeKind.CharacterUnlinked or RecentChangeKind.PlaceNoteRestored or RecentChangeKind.JournalNoteRestored);

    bool TargetIsAsLeft(RecentChange change) => change.Kind switch
    {
        RecentChangeKind.GoldGoalChanged => change.Gold is { } gold && GoldGoals?.Find(gold.Id) == gold.After,
        RecentChangeKind.CollectionGoalChanged => change.Collection is { } collection && CollectionGoals?.Find(collection.Kind, collection.Id) == collection.After,
        RecentChangeKind.GoalArchived => !change.PriorGoals.Any(goal => Tree().Find(goal.Id) is not null),
        RecentChangeKind.GoalDefined => change.GoalId is not null && Tree().StandsAlone(change.GoalId),
        RecentChangeKind.WantedItemRemoved => !HasWanted(change),
        RecentChangeKind.WantedItemAdded or RecentChangeKind.WantedItemChanged => HasWanted(change),

        RecentChangeKind.JournalNoteAdded or RecentChangeKind.JournalNoteEdited or RecentChangeKind.JournalNoteDeleted or RecentChangeKind.JournalNotePinChanged =>
            change.JournalNote is { } note && JournalNote.Same(JournalNotes?.Find(note.Id), note.After),
        RecentChangeKind.PlaceNoteAdded or RecentChangeKind.PlaceNoteEdited or RecentChangeKind.PlaceNoteRemoved =>
            change.PlaceNote is { } place && PlaceNotes?.Find(place.Id) == place.After,
        RecentChangeKind.PvpBonusWeekNoteSet or RecentChangeKind.PvpBonusWeekNoteCleared =>
            change.BonusWeekNote is { } bonus && BonusWeekNote == bonus.After,

        RecentChangeKind.WeeklyReflectionChanged =>
            change.Reflection is { } reflection && Reflections?.Find(reflection.WeekStart) == reflection.After &&
            (reflection.After is not null || Reflections?.Weeks.Length < WeeklyReflectionBook.MaximumWeeks),

        RecentChangeKind.ConsumableGroupSaved or RecentChangeKind.ConsumableGroupRemoved => GroupIsAsLeft(change.Substitution),

        // Whether the link still stands is read from the workspace when the undo is decided.
        RecentChangeKind.CharacterLinked => true,
        _ => change.GoalId is not null && Tree().Find(change.GoalId) is not null
    };

    bool HasWanted(RecentChange change) =>
        change is { OwnerId: { } owner, ItemId: { } item } && Wanted.Any(wanted => wanted.Matches(owner, item));

    GoalTree Tree() => new(Id, Goals, false);

    RecentChanges WithGoals(GoalTree tree) => this with { Goals = tree.Goals };

    RecentChanges Add(RecentChange change) => this with { Entries = [.. Entries.Append(change).TakeLast(MaximumEntries)] };

    static RecentChanges GoalChanged(
        RecentChanges? current, EventContext context, RecentChangeKind kind, AccountGoalId goalId, Func<GoalTree, GoalTree> apply)
    {
        var state = current ?? Empty(context);
        var before = state.Tree();
        if (before.Find(goalId) is not { } prior) return state;

        var tree = apply(before);
        var after = tree.Find(goalId) ?? prior;
        if (kind == RecentChangeKind.GoalEdited && after.Deadline != prior.Deadline) kind = RecentChangeKind.GoalDeadlineChanged;

        // A link change also involves the goals at the other end of each dependency, before and after.
        AccountGoalId[] touches = [goalId, .. prior.DependsOn.Union(after.DependsOn).Where(_ => kind == RecentChangeKind.GoalLinked)];
        return state.WithGoals(tree).Add(GoalChange(context, kind, goalId, after.Name, [prior], touches));
    }

    static RecentChange GoalChange(
        EventContext context, RecentChangeKind kind, AccountGoalId goalId, string name, AccountGoal[] prior, IEnumerable<AccountGoalId> touches) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, [.. touches.Distinct().Select(id => $"goal:{id.Value:N}")], goalId, name, null, null, prior, [], null, CorrelationId: Correlation(context), BulkGroupId: BulkEditRecorded.GroupOf(context));

    static RecentChange WantedChange(EventContext context, RecentChangeKind kind, CharacterId ownerId, int itemId, WantedItem? prior) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, [$"wanted:{ownerId.Value:N}:{itemId}"], null, null, ownerId, itemId, [], [], prior, CorrelationId: Correlation(context), BulkGroupId: BulkEditRecorded.GroupOf(context));

    static RecentChange LinkChange(EventContext context, RecentChangeKind kind, CharacterId aliasId, CharacterId keptId) =>
        new((long)context.SequenceNumber.Value, context.Occurred, kind, [$"link:{aliasId.Value:N}"], null, null, aliasId, null, [], [], null,
            CorrelationId: Correlation(context), OtherCharacterId: keptId);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;

    static RecentChanges Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], [], []);
}

/// <summary>
/// One row of the Recent changes list: what changed, when, and whether it can be undone now. Names of characters
/// and items are resolved by the screen from the roster and the observed catalog. <see cref="StreamId"/> is set for
/// a change recorded on a stream of its own (ADR 0202) and is what the undo command needs to find it;
/// <see cref="Label"/> describes the change, for example a block title, raid name or place note zone.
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
    SourcedSection? PinnedSection = null)
{
    /// <summary>Rows listed at most. The workspace stream keeps 50 entries and every other stream 10; the newest win.</summary>
    public const int MaximumRows = 100;

    /// <summary>The changes inside the undo window, newest first.</summary>
    public static ISubject<IEnumerable<RecentChangeRow>> RecentChangesInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<RecentChanges>(changes => changes.Id == workspaceId),
            // Role and market preference events do not name the workspace; those streams are placed by their ID below.
            models.Observe<StreamChanges>(journal => journal.WorkspaceId == workspaceId || journal.WorkspaceId == null),
            models.Observe<WorkspaceContents>(contents => contents.Id == workspaceId),
            (found, journals, contents) => Rows(workspaceId, found.FirstOrDefault(), journals, contents.FirstOrDefault(), clock.GetUtcNow()))
            .AsLiveQuery();

    /// <summary>
    /// Whether the stream belongs to the workspace: its events named the workspace, or it is the workspace's market
    /// preferences or one of its characters. A journal is never used for a workspace that is deleted or unknown:
    /// a stream that got no removal when its workspace was deleted can still have one (ADR 0202).
    /// </summary>
    /// <param name="journal">The changes of one stream.</param>
    /// <param name="workspaceId">The workspace.</param>
    /// <param name="contents">What the workspace holds.</param>
    /// <returns>True when the stream's changes are listed for the workspace.</returns>
    internal static bool BelongsTo(StreamChanges journal, WorkspaceId workspaceId, WorkspaceContents? contents) =>
        contents is { IsDeleted: false } && contents.Id == workspaceId && (journal.WorkspaceId is { } named
            ? named == workspaceId
            : journal.Id.Value == SellPreferencesId.For(workspaceId).Value || journal.Id.Value == DealPreferencesId.For(workspaceId).Value ||
                contents.CharacterIds.Contains(journal.Id.Value));

    static IEnumerable<RecentChangeRow> Rows(
        WorkspaceId workspaceId, RecentChanges? changes, IEnumerable<StreamChanges> journals, WorkspaceContents? contents, DateTimeOffset now)
    {
        if (contents is { IsDeleted: true }) return [];

        var owned = journals.Where(journal => BelongsTo(journal, workspaceId, contents)).ToArray();
        IEnumerable<RecentChangeRow> onWorkspace = changes is null
            ? []
            : changes.Entries.Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChanges.UndoWindow)
                .Select(entry => new RecentChangeRow(
                    entry.Id, changes.Id, entry.At, entry.Kind, entry.GoalId, entry.GoalName,
                    entry.Kind == RecentChangeKind.GoalRenamed ? entry.PriorGoals.FirstOrDefault()?.Name : null,
                    entry.Bulk?.ChangeCount ?? (entry.Kind == RecentChangeKind.GoalArchived ? entry.PriorGoals.Length : 1),
                    entry.OwnerId, entry.ItemId, (entry.Bulk is null ? changes.AvailabilityOf(entry, now) : BulkAvailability(entry, changes, owned)), entry.UndoOf, entry.CorrelationId,
                    Label: entry.NoteLabel ?? entry.GoalName, OtherCharacterId: entry.OtherCharacterId));
        var onStreams = owned
            .SelectMany(journal => journal.Entries.Where(entry => entry.BulkGroupId is null && now - entry.At <= RecentChanges.UndoWindow)
                .Select(entry => new RecentChangeRow(
                    entry.Id, workspaceId, entry.At, entry.Kind, null, null, null, 1, entry.OwnerId, entry.ItemId,
                    journal.AvailabilityOf(entry, now), entry.UndoOf, entry.CorrelationId, journal.Id.Value, entry.Label, PinnedSection: entry.PinnedSection)));
        return [.. onWorkspace.Concat(onStreams).OrderByDescending(row => row.Id).Take(MaximumRows)];
    }

    static UndoAvailability BulkAvailability(RecentChange entry, RecentChanges changes, StreamChanges[] journals)
    {
        if (entry.Undone) return UndoAvailability.Undone;
        var group = entry.Bulk!;
        var workspaceCount = changes.Entries.Count(member => member.BulkGroupId == group.GroupId);
        var streamCount = journals.Where(journal => group.StreamIds.Contains(journal.Id.Value))
            .Sum(journal => journal.Entries.Count(member => member.BulkGroupId == group.GroupId));
        return workspaceCount + streamCount == group.ChangeCount ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }
}
