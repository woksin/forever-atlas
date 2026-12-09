using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Closing;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Closing;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Goals.History;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Goals.Tree.Linking;
using ForeverAtlas.Goals.Tree.Renaming;
using ForeverAtlas.Goals.Tree.Restoring;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Goals.History.given;

/// <summary>
/// One workspace stream replayed through both the frozen workspace journal and the goals' own history. Each event has
/// its position in <see cref="Script"/> as its sequence number, starting at 1. The script covers every goal kind, a
/// change of another slice, an undo with its marker and a member of a bulk edit with its marker.
/// </summary>
public class a_replayed_goal_journal
{
    protected static readonly DateTimeOffset Now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    protected static readonly WorkspaceId Workspace = WorkspaceId.New();
    protected static readonly CharacterId Character = CharacterId.New();
    protected static readonly AccountGoalId A = new(Guid.NewGuid());
    protected static readonly AccountGoalId B = new(Guid.NewGuid());
    protected static readonly AccountGoalId C = new(Guid.NewGuid());
    protected static readonly AccountGoalId D = new(Guid.NewGuid());
    protected static readonly GoldGoalId Gold = new(Guid.NewGuid());
    protected static readonly CollectibleId Mount = 7;
    protected static readonly Guid Group = Guid.NewGuid();

    /// <summary>The sequence number of the member of the bulk edit.</summary>
    protected const int BulkMember = 17;

    protected static readonly object[] Script =
    [
        new AccountGoalDefined(A, "A", GoalTarget.Manual, [], null, null, []),
        new AccountGoalDefined(B, "B", GoalTarget.Manual, [], null, null, []),
        new AccountGoalDefined(C, "C", GoalTarget.Manual, [], null, A, []),
        new AccountGoalRenamed(A, "A again"),
        new AccountGoalEdited(A, GoalTarget.Manual, [Character], null),
        new AccountGoalEdited(A, GoalTarget.Manual, [Character], Now.AddDays(30)),
        new AccountGoalLinked(B, null, [A]),
        new AccountGoalCompletionMarked(B, true),
        new AccountGoalCompletionMarked(B, false),
        new GoldGoalSet(Gold, "Epic mount", 1000, Character, null, 14, null),
        new CollectionGoalSet(CollectionKind.Mount, Mount, 30, null),
        new CollectionProgressMarked(CollectionKind.Mount, Mount, true),
        new WantedItemSet(Character, 13, null, null),
        new AccountGoalRenamed(B, "B later"),
        new AccountGoalRenamed(B, "B"),
        new ChangeUndone(14),
        new AccountGoalDefined(D, "D", GoalTarget.Manual, [], null, null, []),
        new BulkEditRecorded(Group, 1, []),
        new AccountGoalArchived(A),
        new GoldGoalClosed(Gold),
        new CollectionGoalClosed(CollectionKind.Mount, Mount)
    ];

    /// <summary>Both journals after the first events of the script, followed by wanted items of another slice.</summary>
    /// <param name="events">How many events of the script are replayed.</param>
    /// <param name="wantedItemsAfter">How many wanted items are added afterwards.</param>
    /// <returns>The frozen workspace journal and the goals' own history.</returns>
    private protected static (RecentChanges Legacy, GoalHistory? Own) Replay(int events, int wantedItemsAfter = 0)
    {
        RecentChanges? legacy = null;
        GoalHistory? own = null;
        object[] stream = [.. Script.Take(events), .. Enumerable.Range(100, wantedItemsAfter).Select(item => new WantedItemSet(Character, item, null, null))];
        for (var index = 0; index < stream.Length; index++)
        {
            var context = At(index + 1);
            legacy = Fold(legacy, stream[index], context);
            own = Fold(own, stream[index], context);
        }

        return (legacy!, own);
    }

    static EventContext At(int sequence)
    {
        var context = EventContext.EmptyWithEventSourceId(Workspace) with { Occurred = Now.AddMinutes(sequence - 1000), SequenceNumber = (ulong)sequence };
        return sequence == BulkMember ? context with { Tags = [new Cratis.Chronicle.Tag(BulkEditRecorded.TagFor(Group))] } : context;
    }

    static RecentChanges Fold(RecentChanges? current, object appended, EventContext context) => appended switch
    {
        AccountGoalDefined defined => RecentChanges.Reduce(defined, current, context),
        AccountGoalRenamed renamed => RecentChanges.Reduce(renamed, current, context),
        AccountGoalEdited edited => RecentChanges.Reduce(edited, current, context),
        AccountGoalEditUndone undone => RecentChanges.Reduce(undone, current, context),
        AccountGoalLinked linked => RecentChanges.Reduce(linked, current, context),
        AccountGoalCompletionMarked marked => RecentChanges.Reduce(marked, current, context),
        AccountGoalArchived archived => RecentChanges.Reduce(archived, current, context),
        AccountGoalsRestored restored => RecentChanges.Reduce(restored, current, context),
        GoldGoalSet set => RecentChanges.Reduce(set, current, context),
        GoldGoalClosed closed => RecentChanges.Reduce(closed, current, context),
        GoldGoalRestored restored => RecentChanges.Reduce(restored, current, context),
        CollectionGoalSet set => RecentChanges.Reduce(set, current, context),
        CollectionProgressMarked marked => RecentChanges.Reduce(marked, current, context),
        CollectionGoalClosed closed => RecentChanges.Reduce(closed, current, context),
        CollectionGoalRestored restored => RecentChanges.Reduce(restored, current, context),
        WantedItemSet wanted => RecentChanges.Reduce(wanted, current, context),
        BulkEditRecorded recorded => RecentChanges.Reduce(recorded, current, context),
        ChangeUndone undone => RecentChanges.Reduce(undone, current, context),
        _ => throw new ArgumentOutOfRangeException(nameof(appended), appended, "The workspace journal does not fold this event.")
    };

    // An event the history does not handle never reaches it, as with the observer.
    static GoalHistory? Fold(GoalHistory? current, object appended, EventContext context) => appended switch
    {
        AccountGoalDefined defined => GoalHistory.Reduce(defined, current, context),
        AccountGoalRenamed renamed => GoalHistory.Reduce(renamed, current, context),
        AccountGoalEdited edited => GoalHistory.Reduce(edited, current, context),
        AccountGoalEditUndone undone => GoalHistory.Reduce(undone, current, context),
        AccountGoalLinked linked => GoalHistory.Reduce(linked, current, context),
        AccountGoalCompletionMarked marked => GoalHistory.Reduce(marked, current, context),
        AccountGoalArchived archived => GoalHistory.Reduce(archived, current, context),
        AccountGoalsRestored restored => GoalHistory.Reduce(restored, current, context),
        GoldGoalSet set => GoalHistory.Reduce(set, current, context),
        GoldGoalClosed closed => GoalHistory.Reduce(closed, current, context),
        GoldGoalRestored restored => GoalHistory.Reduce(restored, current, context),
        CollectionGoalSet set => GoalHistory.Reduce(set, current, context),
        CollectionProgressMarked marked => GoalHistory.Reduce(marked, current, context),
        CollectionGoalClosed closed => GoalHistory.Reduce(closed, current, context),
        CollectionGoalRestored restored => GoalHistory.Reduce(restored, current, context),
        ChangeUndone undone => GoalHistory.Reduce(undone, current, context),
        _ => current
    };
}
