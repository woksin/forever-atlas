using Cratis.Chronicle.Events;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Market.Watchlist.History.for_WatchlistUndo;

public class when_deciding_the_undo_of_a_watchlist_change
{
    const int Item = 2589;
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly MarketKey market = new("fixture-market");
    static readonly WatchlistEntryId stream = new(Guid.NewGuid());
    static readonly Guid group = Guid.NewGuid();

    static EventContext At(ulong sequence, EventSourceId source) =>
        EventContext.EmptyWithEventSourceId(source) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static WatchlistGroupHistory Groups(params string?[] names)
    {
        WatchlistGroupHistory? history = null;
        var sequence = 2UL;
        foreach (var name in names)
            history = WatchlistGroupHistory.Reduce(new WatchlistGroupChanged(workspace, group, name), history, At(++sequence, WatchlistGroupsId.For(workspace)));
        return history!;
    }

    static WatchlistGroups Current(WatchlistGroup[] groups) => new(WatchlistGroupsId.For(workspace), workspace, groups);

    static WatchlistItemHistory Organized(bool added, params string[] tags)
    {
        var history = added ? WatchlistItemHistory.Reduce(new ItemAddedToWatchlist(workspace, market, Item), null, At(2, stream)) : null;
        var sequence = 2UL;
        foreach (var tag in tags)
            history = WatchlistItemHistory.Reduce(new WatchlistItemOrganized(workspace, market, Item, new WatchlistOrganization([], [tag])), history, At(++sequence, stream));
        return history!;
    }

    [Theory]
    [InlineData(null, "Herbs", null)]
    [InlineData("Herbs", "Flowers", "Herbs")]
    [InlineData("Herbs", null, "Herbs")]
    public void should_write_the_earlier_group_name_back(string? before, string? after, string? restored)
    {
        string?[] names = before is null ? [after] : [before, after];
        var history = Groups(names);

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, Current(history.Groups));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WatchlistGroupChanged(workspace, group, restored));
    }

    [Fact]
    public void should_refuse_when_the_group_is_no_longer_as_the_change_left_it()
    {
        var history = Groups("Herbs", "Flowers");

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, Current([new WatchlistGroup(group, "Ore")]));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_when_the_groups_belong_to_another_workspace_or_are_gone()
    {
        var history = Groups("Herbs", "Flowers");
        var elsewhere = Current(history.Groups) with { WorkspaceId = WorkspaceId.New() };
        WatchlistGroups? gone = null;

        WatchlistUndo.Decide(workspace, history.Entries[^1], history, elsewhere).Problem.ShouldEqual(UndoProblem.StateChanged);
        WatchlistUndo.Decide(workspace, history.Entries[^1], history, gone).Problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_without_a_code_when_the_earlier_name_is_now_used_by_another_group()
    {
        var history = Groups("Herbs", null);

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, Current([new WatchlistGroup(Guid.NewGuid(), "herbs")]));

        compensation.ShouldBeNull();
        problem.ShouldEqual(new UndoProblem("The earlier group no longer fits within the group limit or its name is now in use."));
    }

    [Fact]
    public void should_decide_a_later_member_of_a_group_against_what_the_earlier_undo_leaves()
    {
        var history = Groups("Herbs", "Flowers", "Ore");
        var newest = history.Entries[^1];
        var older = history.Entries[^2];
        var (compensation, _) = WatchlistUndo.Decide(workspace, newest, history, Current(history.Groups));

        var after = history.After(compensation!, 100, DateTimeOffset.UnixEpoch).Undo(newest.Id, 101);
        var (second, problem) = WatchlistUndo.Decide(workspace, after.Find(older.Id)!, after, Current(after.Groups));

        after.AvailabilityOf(after.Find(older.Id)!, DateTimeOffset.UnixEpoch).ShouldEqual(UndoAvailability.Available);
        problem.ShouldBeNull();
        second.ShouldEqual(new WatchlistGroupChanged(workspace, group, "Herbs"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void should_write_the_earlier_groups_and_tags_of_the_item_back(bool tagged)
    {
        var history = tagged ? Organized(true, "raid", "flask") : Organized(true, "flask");
        var expected = tagged ? new WatchlistOrganization([], ["raid"]) : WatchlistOrganization.Empty;

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, history.Watched);

        problem.ShouldBeNull();
        var organized = (WatchlistItemOrganized)compensation!;
        (organized.WorkspaceId, organized.MarketKey, organized.ItemId).ShouldEqual((workspace, market, Item));
        organized.Organization!.SameAs(expected).ShouldBeTrue();
    }

    [Fact]
    public void should_stop_watching_an_item_the_change_started_watching()
    {
        var history = Organized(false, "raid");

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, history.Watched);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WatchlistItemOrganized(workspace, market, Item, null));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("reorganized")]
    [InlineData("alert")]
    [InlineData("elsewhere")]
    public void should_refuse_when_the_item_is_no_longer_as_the_change_left_it(string difference)
    {
        var history = Organized(false, "raid");
        WatchlistEntry? current = difference switch
        {
            "missing" => null,
            "reorganized" => history.Watched! with { Organization = new WatchlistOrganization([], ["flask"]) },
            "alert" => history.Watched! with { AlertBelowCopper = 100 },
            _ => history.Watched! with { WorkspaceId = WorkspaceId.New() }
        };

        var (compensation, problem) = WatchlistUndo.Decide(workspace, history.Entries[^1], history, current);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
