using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Changes.BulkEditing;

public enum BulkEditAction
{
    GoalOwners = 1,
    GoalDone = 2,
    GoalArchive = 3,
    WantedMove = 4,
    WantedRemove = 5,
    Restock = 6,
    ReminderClose = 7,
    ReminderSnooze = 8,
    ReminderCharacter = 9,
    CharacterRoles = 10
}

public record BulkWantedRow(Guid OwnerId, int ItemId);

public record BulkRestockProfile(Guid CharacterId, RestockTargetInput[] Before, RestockTargetInput[] After);

public record BulkReminderRow(Guid Id, DateTimeOffset? Until = null, DateTimeOffset? OccurrenceDueAt = null);

/// <summary>Decides every row with the workspace and row streams guarded, then returns a single routed append.</summary>
[Command]
public record ApplyBulkEdit(
    WorkspaceId WorkspaceId,
    BulkEditAction Action,
    Guid[]? Ids = null,
    Guid[]? Owners = null,
    Guid? CharacterId = null,
    CharacterRole[]? Roles = null,
    BulkWantedRow[]? Wanted = null,
    BulkRestockProfile[]? Profiles = null,
    BulkReminderRow[]? Reminders = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, GoalTree? tree, GoldGoalBook? gold, CollectionGoalBook? collections, WantedList? wanted,
        IDecisionReads reads, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");
        var events = new List<EventForEventSourceId>();
        var problem = Action switch
        {
            BulkEditAction.GoalOwners or BulkEditAction.GoalDone or BulkEditAction.GoalArchive => await Goals(workspace, tree, gold, collections, reads, events),
            BulkEditAction.WantedMove or BulkEditAction.WantedRemove => await WantedItems(workspace, wanted, reads, events),
            BulkEditAction.Restock => await Restock(workspace, reads, events),
            BulkEditAction.ReminderClose or BulkEditAction.ReminderSnooze or BulkEditAction.ReminderCharacter => await ReminderRows(workspace, reads, clock.GetUtcNow(), events),
            BulkEditAction.CharacterRoles => await SetRoles(workspace, reads, events),
            _ => InvalidSelection()
        };
        if (problem is not null) return problem;
        return Record(WorkspaceId, events);
    }

    internal static Result<IEnumerable<EventForEventSourceId>, ValidationResult> Record(WorkspaceId workspaceId, List<EventForEventSourceId> events)
    {
        if (events.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (events.Count > UndoChanges.MaximumChanges) return InvalidSelection();

        var group = Guid.NewGuid();
        var streams = events.Select(entry => Guid.Parse(entry.EventSourceId.Value)).Where(id => id != workspaceId.Value).Distinct().ToArray();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            [.. events.Select(entry => entry with { Tags = [BulkEditRecorded.TagFor(group)] }), new(workspaceId, new BulkEditRecorded(group, events.Count, streams))]);
    }

    async Task<ValidationResult?> Goals(WorkspaceContents workspace, GoalTree? tree, GoldGoalBook? gold, CollectionGoalBook? collections,
        IDecisionReads reads, List<EventForEventSourceId> events)
    {
        if (!ValidIds(Ids)) return InvalidSelection();
        if (tree is not { IsDeleted: false }) return Missing("Goal");
        var selected = Ids!.Select(id => tree.Find(new(id))).ToArray();
        if (selected.Any(goal => goal is null)) return Missing("Goal");
        var goals = selected.OfType<AccountGoal>().ToArray();
        if (Action == BulkEditAction.GoalOwners) return await ChangeOwners(goals, workspace, tree, gold, collections, reads, events);
        if (Action == BulkEditAction.GoalDone)
            events.AddRange(goals.Where(goal => goal.MarkedDoneAt is null).Select(goal => new EventForEventSourceId(WorkspaceId, new AccountGoalCompletionMarked(goal.Id, true))));
        else
            events.AddRange(goals.Where(goal => !goals.Any(parent => parent.Id != goal.Id && tree.SubtreeOf(parent.Id).Contains(goal.Id)))
                .Select(goal => new EventForEventSourceId(WorkspaceId, new AccountGoalArchived(goal.Id))));
        return null;
    }

    async Task<ValidationResult?> ChangeOwners(AccountGoal[] goals, WorkspaceContents workspace, GoalTree tree, GoldGoalBook? gold,
        CollectionGoalBook? collections, IDecisionReads reads, List<EventForEventSourceId> events)
    {
        var ids = Owners ?? [];
        if (ids.Length > 0 && !ValidIds(ids, GoalTree.MaximumOwners)) return InvalidSelection();
        foreach (var id in ids)
            if (await Member(id, workspace, reads) is null) return Missing("Character");

        CharacterId[] owners = [.. ids.Select(id => new CharacterId(id))];
        foreach (var goal in goals)
        {
            var decision = await new EditAccountGoal(WorkspaceId, goal.Id, goal.Target, owners, null, true).Handle(tree, gold, collections, reads);
            if (decision.TryGetError(out var problem)) return problem;
            if (decision.TryGetResult(out var edited)) events.AddRange(edited.Select(entry => new EventForEventSourceId(WorkspaceId, entry)));
        }
        return null;
    }

    async Task<ValidationResult?> WantedItems(WorkspaceContents workspace, WantedList? list, IDecisionReads reads, List<EventForEventSourceId> events)
    {
        var move = Action == BulkEditAction.WantedMove;
        if (!ValidWantedSelection(Wanted, move)) return InvalidSelection();
        if (list is null || list.Id != WorkspaceId) return Missing("Wanted item");
        if (move && await Member(CharacterId, workspace, reads) is null) return Missing("Character");
        var target = move ? new CharacterId(CharacterId!.Value) : null;
        var movedItems = new HashSet<int>();
        foreach (var row in Wanted!)
        {
            if (!workspace.CharacterIds.Contains(row.OwnerId)) return Missing("Wanted item");
            var owner = new CharacterId(row.OwnerId);
            var item = list.Items.FirstOrDefault(item => item.Matches(owner, row.ItemId));
            if (item is null) return Missing("Wanted item");
            if (owner == target) continue;
            events.Add(new(WorkspaceId, new WantedItemRemoved(owner, row.ItemId)));
            if (target is not null && await MoveWantedItem(item, target, list, movedItems, reads, events) is { } problem)
                return problem;
        }
        return null;
    }

    async Task<ValidationResult?> MoveWantedItem(WantedItem item, CharacterId target, WantedList list,
        HashSet<int> movedItems, IDecisionReads reads, List<EventForEventSourceId> events)
    {
        if (!movedItems.Add(item.ItemId) || list.Items.Any(other => other.Matches(target, item.ItemId)))
            return ValidationResult.Error("The destination already has this wanted item.", [nameof(Wanted)]);
        var id = ItemInfoId.For(WorkspaceId, item.ItemId);
        if ((await reads.Get<ItemInfo>(id.Value)).Instance is not { } observed || observed.WorkspaceId != WorkspaceId)
            return Missing("Observed item");
        events.Add(new(WorkspaceId, new WantedItemSet(target, item.ItemId, item.TargetCopper, item.Note)));
        return null;
    }

    static bool ValidWantedSelection(BulkWantedRow[]? selected, bool move) =>
        selected is { Length: > 0 } && selected.Length <= UndoChanges.MaximumChanges / (move ? 2 : 1) &&
        selected.All(row => row is not null && row.OwnerId != Guid.Empty && row.ItemId > 0) && selected.Distinct().Count() == selected.Length;

    async Task<ValidationResult?> Restock(WorkspaceContents workspace, IDecisionReads reads, List<EventForEventSourceId> events)
    {
        if (Profiles is not { Length: > 0 } || Profiles.Any(row => row is null) || !ValidIds(Profiles.Select(row => row.CharacterId).ToArray()))
            return InvalidSelection();
        var validator = new SaveRestockProfileValidator();
        foreach (var row in Profiles)
        {
            var owner = new CharacterId(row.CharacterId);
            if (await Member(row.CharacterId, workspace, reads) is null) return Missing("Character");
            var command = new SaveRestockProfile(WorkspaceId, [owner], row.After);
            if (row.Before is null || row.Before.Any(item => item is null) || !validator.Validate(command).IsValid) return InvalidSelection();
            var id = RestockProfileId.For(WorkspaceId, owner);
            var current = (await reads.Get<RestockProfile>(id.Value)).Instance;
            if (current is not null && (current.WorkspaceId != WorkspaceId || current.CharacterId != owner)) return Missing("Restock profile");
            var before = current?.Items ?? [];
            if (!before.OrderBy(item => item.ItemId).SequenceEqual(row.Before.Select(item => item.ToTarget()).OrderBy(item => item.ItemId)))
                return ValidationResult.Error("A restock profile changed after the preview. Open a new preview.", [nameof(Profiles)]);
            var after = row.After.Select(item => item.ToTarget()).ToArray();
            if (!before.SequenceEqual(after)) events.Add(new(id, new RestockProfileSaved(WorkspaceId, owner, after)));
        }
        return null;
    }

    async Task<ValidationResult?> ReminderRows(WorkspaceContents workspace, IDecisionReads reads, DateTimeOffset now, List<EventForEventSourceId> events)
    {
        if (Reminders is not { Length: > 0 } || Reminders.Any(row => row is null) || !ValidIds(Reminders.Select(row => row.Id).ToArray()))
            return InvalidSelection();
        var assign = Action == BulkEditAction.ReminderCharacter;
        if (assign && CharacterId is not null && await Member(CharacterId, workspace, reads) is null) return Missing("Character");
        CharacterId? target = CharacterId is { } character ? new(character) : null;
        foreach (var row in Reminders)
        {
            var reminder = (await reads.Get<Reminder>(row.Id)).Instance;
            if (reminder is not { CompletedAt: null } || reminder.WorkspaceId != WorkspaceId ||
                (reminder.CharacterId is { } owner && await Member(owner.Value, workspace, reads) is null)) return Missing("Reminder");
            if (ReminderEvent(row, reminder, target, now, out var change) is { } problem) return problem;
            if (change is not null) events.Add(new(reminder.Id, change));
        }
        return null;
    }

    ValidationResult? ReminderEvent(BulkReminderRow row, Reminder reminder, CharacterId? target, DateTimeOffset now, out object? change)
    {
        change = null;
        if (Action == BulkEditAction.ReminderCharacter)
        {
            if (reminder.CharacterId != target) change = new ReminderCharacterChanged(target);
            return null;
        }
        if (Action == BulkEditAction.ReminderClose)
        {
            change = new ReminderCompleted();
            return null;
        }
        if (row.Until is not { } until) return InvalidSelection();
        var decision = new SnoozeReminder(reminder.Id, until, row.OccurrenceDueAt).Decide(reminder, now);
        if (decision.TryGetError(out var problem)) return problem;
        if (decision.TryGetResult(out var snoozed) && reminder.SnoozedUntil != snoozed.Until) change = snoozed;
        return null;
    }

    async Task<ValidationResult?> SetRoles(WorkspaceContents workspace, IDecisionReads reads, List<EventForEventSourceId> events)
    {
        if (!ValidIds(Ids) || Roles is null || !CharacterRolesSet.IsValid(Roles)) return InvalidSelection();
        var roles = Roles.Order().ToArray();
        foreach (var id in Ids!)
        {
            if (await Member(id, workspace, reads) is not { } character) return Missing("Character");
            if (!roles.SequenceEqual(character.Roles ?? [])) events.Add(new(character.Id, new CharacterRolesSet(roles)));
        }
        return null;
    }

    async Task<CharacterDetail?> Member(Guid? id, WorkspaceContents workspace, IDecisionReads reads) =>
        id is { } key && workspace.CharacterIds.Contains(key) &&
        (await reads.Get<CharacterDetail>(key)).Instance is { RetiredAt: null } character && character.WorkspaceId == WorkspaceId ? character : null;

    internal static bool ValidIds(Guid[]? ids, int maximum = UndoChanges.MaximumChanges) =>
        ids is { Length: > 0 } && ids.Length <= maximum && !ids.Contains(Guid.Empty) && ids.Distinct().Count() == ids.Length;

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(Action)]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}
