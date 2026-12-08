using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Linking.History;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Characters.Identity.Linking.History.given;

/// <summary>
/// One workspace stream replayed through both the frozen workspace journal and the links' own history. Each event has
/// the sequence number the script gives it; the numbers left out are the releases of an alias, which are on the
/// alias's own stream. The script covers a link that stands, one removed by hand and made again, one undone with its
/// marker, and a change and an undo of another slice.
/// </summary>
public class a_replayed_link_journal
{
    protected static readonly DateTimeOffset Now = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);
    protected static readonly WorkspaceId Workspace = WorkspaceId.New();
    protected static readonly CharacterId Character = CharacterId.New();
    protected static readonly CharacterId FirstAlias = CharacterId.New();
    protected static readonly CharacterId FirstKept = CharacterId.New();
    protected static readonly CharacterId SecondAlias = CharacterId.New();
    protected static readonly CharacterId SecondKept = CharacterId.New();
    protected static readonly CharacterId ThirdAlias = CharacterId.New();
    protected static readonly CharacterId ThirdKept = CharacterId.New();

    /// <summary>The link that is undone, the unlinking its undo wrote and the marker of that undo.</summary>
    protected const int UndoneLink = 7;
    protected const int UndoResult = 8;
    protected const int UndoMarker = 10;

    /// <summary>The change of another slice that is undone, and the marker of that undo.</summary>
    protected const int OtherSlicesChange = 11;
    protected const int OtherSlicesMarker = 13;

    protected static readonly (int Sequence, object Event)[] Script =
    [
        (1, new CharacterIdentitiesLinked(FirstKept, FirstAlias)),
        (2, new CharacterIdentitiesLinked(SecondKept, SecondAlias)),
        (3, new WantedItemSet(Character, 13, null, null)),
        (4, new CharacterIdentitiesUnlinked(FirstKept, FirstAlias)),
        (6, new CharacterIdentitiesLinked(FirstKept, FirstAlias)),
        (UndoneLink, new CharacterIdentitiesLinked(ThirdKept, ThirdAlias)),
        (UndoResult, new CharacterIdentitiesUnlinked(ThirdKept, ThirdAlias)),
        (UndoMarker, new ChangeUndone(UndoneLink)),
        (OtherSlicesChange, new WantedItemSet(Character, 14, null, null)),
        (12, new WantedItemSet(Character, 14, 3, null)),
        (OtherSlicesMarker, new ChangeUndone(OtherSlicesChange))
    ];

    /// <summary>Both journals after the first events of the script, followed by wanted items of another slice.</summary>
    /// <param name="events">How many events of the script are replayed.</param>
    /// <param name="wantedItemsAfter">How many wanted items are added afterwards.</param>
    /// <returns>The frozen workspace journal, the links' own history and the links that stand.</returns>
    private protected static (RecentChanges Legacy, CharacterLinkHistory? Own, CharacterIdentityRoute[] Routes) Replay(int events, int wantedItemsAfter = 0)
    {
        RecentChanges? legacy = null;
        CharacterLinkHistory? own = null;
        CharacterIdentityRoute[] routes = [];
        (int Sequence, object Event)[] stream =
        [
            .. Script.Take(events),
            .. Enumerable.Range(100, wantedItemsAfter).Select(item => (item, (object)new WantedItemSet(Character, item, null, null)))
        ];
        foreach (var (sequence, appended) in stream)
        {
            var context = At(sequence);
            legacy = Fold(legacy, appended, context);
            own = Fold(own, appended, context);
            routes = Fold(routes, appended);
        }

        return (legacy!, own, routes);
    }

    protected static EventContext At(int sequence) =>
        EventContext.EmptyWithEventSourceId(Workspace) with { Occurred = Now.AddMinutes(sequence - 1000), SequenceNumber = (ulong)sequence };

    static RecentChanges Fold(RecentChanges? current, object appended, EventContext context) => appended switch
    {
        CharacterIdentitiesLinked linked => RecentChanges.Reduce(linked, current, context),
        CharacterIdentitiesUnlinked unlinked => RecentChanges.Reduce(unlinked, current, context),
        WantedItemSet wanted => RecentChanges.Reduce(wanted, current, context),
        ChangeUndone undone => RecentChanges.Reduce(undone, current, context),
        _ => throw new ArgumentOutOfRangeException(nameof(appended), appended, "The workspace journal does not fold this event.")
    };

    // An event the history does not handle never reaches it, as with the observer.
    static CharacterLinkHistory? Fold(CharacterLinkHistory? current, object appended, EventContext context) => appended switch
    {
        CharacterIdentitiesLinked linked => CharacterLinkHistory.Reduce(linked, current, context),
        CharacterIdentitiesUnlinked unlinked => CharacterLinkHistory.Reduce(unlinked, current, context),
        ChangeUndone undone => CharacterLinkHistory.Reduce(undone, current, context),
        _ => current
    };

    // The links that stand, as the workspace keeps them: one per alias.
    static CharacterIdentityRoute[] Fold(CharacterIdentityRoute[] routes, object appended) => appended switch
    {
        CharacterIdentitiesLinked linked =>
            [.. routes.Where(route => route.AliasCharacterId != linked.AliasCharacterId.Value), new(linked.AliasCharacterId.Value, linked.KeptCharacterId.Value)],
        CharacterIdentitiesUnlinked unlinked => [.. routes.Where(route => route.AliasCharacterId != unlinked.AliasCharacterId.Value)],
        _ => routes
    };
}
