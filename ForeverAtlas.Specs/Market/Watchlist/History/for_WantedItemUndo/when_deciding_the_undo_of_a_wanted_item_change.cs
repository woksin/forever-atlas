using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Watchlist.History.for_WantedItemUndo;

public class when_deciding_the_undo_of_a_wanted_item_change
{
    const int Cloth = 2589;
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId owner = CharacterId.New();
    static readonly WantedItem earlier = new(owner, Cloth, 500, "for bandages");

    static WantedItemEntry Change(WantedItemChangeKind kind, WantedItem? prior) => new(7, DateTimeOffset.UnixEpoch, kind, owner, Cloth, prior);

    static WantedList List(params WantedItem[] items) => new(workspace, items);

    static CharacterDetail Character(Guid id, WorkspaceId home) =>
        new(new(id), home, "Juniper", "Mage", "Human", 35, "Alliance", "EU", "PvE", DateTimeOffset.UnixEpoch, false, []);

    static Task<CharacterDetail?> Active(Guid id) => Task.FromResult<CharacterDetail?>(Character(id, workspace));

    static Task<CharacterDetail?> Gone(Guid id) => Task.FromResult<CharacterDetail?>(null);

    static Task<CharacterDetail?> Elsewhere(Guid id) => Task.FromResult<CharacterDetail?>(Character(id, WorkspaceId.New()));

    [Fact]
    public async Task should_remove_an_added_item()
    {
        var (compensation, problem) = await WantedItemUndo.Decide(workspace, Change(WantedItemChangeKind.Added, null), List(new WantedItem(owner, Cloth, null, null)), Gone);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WantedItemRemoved(owner, Cloth));
    }

    [Theory]
    [InlineData(WantedItemChangeKind.Changed, true)]
    [InlineData(WantedItemChangeKind.Removed, false)]
    public async Task should_write_the_earlier_entry_back(WantedItemChangeKind kind, bool present)
    {
        var list = present ? List(new WantedItem(owner, Cloth, 900, null)) : List();

        var (compensation, problem) = await WantedItemUndo.Decide(workspace, Change(kind, earlier), list, Active);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WantedItemSet(owner, Cloth, 500, "for bandages"));
    }

    public enum Refusal
    {
        AddedItemGone,
        ChangedItemGone,
        NoEarlierEntry,
        ListFull,
        OwnerGone,
        OwnerInAnotherWorkspace
    }

    // The wording is the legacy command's, which the Recent changes list and the toast show as it is.
    [Theory]
    [InlineData(Refusal.AddedItemGone, "That wanted item is no longer in this workspace.")]
    [InlineData(Refusal.ChangedItemGone, "That wanted item is no longer in this workspace.")]
    [InlineData(Refusal.NoEarlierEntry, "That change cannot be undone.")]
    [InlineData(Refusal.ListFull, "Remove a wanted item first. The list holds up to 500 entries.")]
    [InlineData(Refusal.OwnerGone, "The owner is no longer an active character in this workspace.")]
    [InlineData(Refusal.OwnerInAnotherWorkspace, "The owner is no longer an active character in this workspace.")]
    public async Task should_refuse_with_the_legacy_wording(Refusal refusal, string expected)
    {
        var full = List([.. Enumerable.Range(1, WantedList.MaximumItems).Select(item => new WantedItem(CharacterId.New(), item + 100_000, null, null))]);
        Func<Guid, Task<CharacterDetail?>> active = Active;
        var (change, list, character) = refusal switch
        {
            Refusal.AddedItemGone => (Change(WantedItemChangeKind.Added, null), List(), active),
            Refusal.ChangedItemGone => (Change(WantedItemChangeKind.Changed, earlier), List(), active),
            Refusal.NoEarlierEntry => (Change(WantedItemChangeKind.Removed, null), List(), active),
            Refusal.ListFull => (Change(WantedItemChangeKind.Removed, earlier), full, active),
            Refusal.OwnerGone => (Change(WantedItemChangeKind.Removed, earlier), List(), Gone),
            _ => (Change(WantedItemChangeKind.Removed, earlier), List(), Elsewhere)
        };

        var (compensation, problem) = await WantedItemUndo.Decide(workspace, change, list, character);

        compensation.ShouldBeNull();
        problem.ShouldEqual(expected);
    }
}
