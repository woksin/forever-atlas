using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Market.Watchlist.OrganizingItem.for_OrganizeWatchlistItem;

public class when_a_group_is_removed_before_commit : Specification
{
    const int ItemId = 13463;
    readonly CommandScenario<OrganizeWatchlistItem> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly MarketKey _market = new("eu/forever/alliance");
    readonly Guid _group = Guid.NewGuid();
    CommandResult _result = null!;

    void Establish()
    {
        var groups = WatchlistGroupsId.For(_workspace);
        var entry = WatchlistEntryId.For(_workspace, _market, ItemId);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.Given.ForEventSource(groups).Events(new WatchlistGroupChanged(_workspace, _group, "Materials"));
        _scenario.Given.ForEventSource(entry).Events(new ItemAddedToWatchlist(_workspace, _market, ItemId));
        // The command only writes to the entry source; the nested read must guard the group source.
        _scenario.AppendConcurrently(groups, new WatchlistGroupChanged(_workspace, _group, null));
    }

    async Task Because() => _result = await _scenario.Execute(
        new(_workspace, _market, ItemId, new([_group], []), false), TestContext.Current.CancellationToken);

    [Fact]
    public async Task should_refuse_the_stale_organization_without_appending()
    {
        _result.ValidationResults.ShouldContain(rule =>
            rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");
        await _scenario.ShouldNotHaveAppendedEvents();
    }

    async Task Destroy() => await _scenario.DisposeAsync();
}
