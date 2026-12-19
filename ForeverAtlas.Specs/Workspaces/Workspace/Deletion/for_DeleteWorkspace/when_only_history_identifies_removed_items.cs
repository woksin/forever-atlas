using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.History;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.History;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.History;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Profile.History;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Notifications.AlertDelivery.Recording;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.History;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Deletion.for_DeleteWorkspace;

public class when_only_history_identifies_removed_items : Specification
{
    readonly SqliteConnection _connection = new("Data Source=:memory:");
    readonly CommandScenario<DeleteWorkspace> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _unindexed = CharacterId.New();
    readonly CharacterId _otherUnindexed = CharacterId.New();
    EmptyDirectory _directory = null!;
    (EventSourceId Stream, Func<CommandScenario<DeleteWorkspace>, Task> ShouldHaveFamilyRemoval)[] _ownedStreams = [];
    EventSourceId[] _otherStreams = [];
    CommandResult _result = null!;

    async Task Establish()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _connection.OpenAsync(cancellationToken);
        _directory = new EmptyDirectory(_connection);
        await _directory.Database.EnsureCreatedAsync(cancellationToken);
        _scenario.Services.AddSingleton<ForeverAtlasDbContext>(_directory);
        _scenario.Services.AddSingleton<IInstancesOf<IWorkspaceStreamHistory>>(new KnownInstancesOf<IWorkspaceStreamHistory>(
        [
            new MailRoutingRuleChangeSource(), new WeekBlockChangeSource(), new ReminderChangeSource(),
            new RestockProfileChangeSource(), new WatchlistChangeSource(), new CharacterChangeStreamHistory()
        ]));
        var otherWorkspace = WorkspaceId.New();
        _ownedStreams = GivenRemovedItems(_scenario, _workspace);
        _otherStreams = GivenRemovedItems(_scenario, otherWorkspace).Select(owned => owned.Stream).ToArray();
        _scenario.Given.ForEventSource(_unindexed).Events(new RosterPlanSet(_workspace, new(["Alchemy"], [], [])));
        _scenario.Given.ForEventSource(_otherUnindexed).Events(new RosterPlanSet(otherWorkspace, new(["Alchemy"], [], [])));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, "DELETE"), TestContext.Current.CancellationToken);

    [Fact]
    public void should_allow_deletion() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_delete_the_workspace() => _scenario.ShouldHaveAppendedEvent<DeleteWorkspace, WorkspaceDeleted>(_workspace);

    [Fact]
    public async Task should_remove_each_owned_stream()
    {
        foreach (var (_, shouldHaveFamilyRemoval) in _ownedStreams)
        {
            await shouldHaveFamilyRemoval(_scenario);
        }
    }

    [Fact]
    public async Task should_not_append_the_generic_removal()
    {
        foreach (var (stream, _) in _ownedStreams)
        {
            var missing = await Catch.Exception(() => _scenario.ShouldHaveAppendedEvent<DeleteWorkspace, WorkspaceItemRemoved>(stream));
            missing.ShouldNotBeNull();
        }
    }

    [Fact]
    public async Task should_leave_other_workspaces_alone()
    {
        foreach (var stream in _otherStreams)
        {
            await _scenario.ShouldNotHaveAppendedEvents(stream);
        }
    }

    [Fact]
    public async Task should_remove_an_unindexed_character_only_from_the_named_workspace()
    {
        await _scenario.ShouldHaveAppendedEvent<DeleteWorkspace, CharacterRemovedWithWorkspace>(_unindexed);
        await _scenario.ShouldNotHaveAppendedEvents(_otherUnindexed);
    }

    async Task Destroy()
    {
        await _scenario.DisposeAsync();
        if (_directory is not null)
        {
            await _directory.DisposeAsync();
        }
        await _connection.DisposeAsync();
    }

    static (EventSourceId Stream, Func<CommandScenario<DeleteWorkspace>, Task> ShouldHaveFamilyRemoval)[] GivenRemovedItems(CommandScenario<DeleteWorkspace> scenario, WorkspaceId workspace)
    {
        var character = CharacterId.New();
        var rule = MailRoutingRuleId.New();
        var block = WeekBlockId.New();
        var reminder = ReminderId.New();
        var recurring = ReminderId.New();
        var profile = RestockProfileId.For(workspace, character);
        var market = MarketKey.For("eu", "forever", "alliance");
        const int itemId = 2589;
        var watch = WatchlistEntryId.For(workspace, market, itemId);
        var groups = WatchlistGroupsId.For(workspace);
        var group = Guid.NewGuid();
        var alert = new AlertId(Guid.NewGuid());

        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false), new WorkspaceAlertIndexed(alert));
        scenario.Given.ForEventSource(alert).Events(new AlertHeldBack(workspace, new("reminder:fixture"), "agenda", "quiet-hours",
            DateTimeOffset.UnixEpoch, "Reminder due", "Craft"));
        // Other items have no character or workspace indexes and have to come from retained history.
        scenario.Given.ForEventSource(rule).Events(
            new MailRoutingRuleDefined(workspace, "Cloth", MailRoutingMatch.ItemList, [itemId], null, character, 0, 0),
            new MailRoutingRuleRemoved());
        scenario.Given.ForEventSource(block).Events(
            new WeekBlockPlaced(workspace, null, WeekBlockRules.Craft, "Craft", "2031-05-04", 480, 30, WeekBlockRules.Manual, null),
            new WeekBlockRemoved());
        scenario.Given.ForEventSource(reminder).Events(
            new ReminderCreated(workspace, null, "Craft", DateTimeOffset.UnixEpoch), new ReminderCreationUndone());
        scenario.Given.ForEventSource(recurring).Events(
            new RecurringReminderCreated(workspace, null, "Craft each day", new("1970-01-01", "00:00", "UTC", 1), DateTimeOffset.UnixEpoch),
            new ReminderCreationUndone());
        scenario.Given.ForEventSource(profile).Events(
            new RestockProfileSaved(workspace, character, [new(itemId, "Linen Cloth", 20, null)]),
            new RestockProfileSaveUndone(workspace, character, [], null));
        scenario.Given.ForEventSource(watch).Events(
            new ItemAddedToWatchlist(workspace, market, itemId),
            new WatchlistItemOrganized(workspace, market, itemId, new([], ["Materials"])),
            new ItemRemovedFromWatchlist(workspace, market, itemId));
        scenario.Given.ForEventSource(groups).Events(
            new WatchlistGroupChanged(workspace, group, "Materials"), new WatchlistGroupChanged(workspace, group, null));

        return
        [
            (alert, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, AlertRemovedWithWorkspace>(alert)),
            (rule, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, MailRoutingRuleRemovedWithWorkspace>(rule)),
            (block, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, WeekBlockRemovedWithWorkspace>(block)),
            (reminder, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, ReminderRemovedWithWorkspace>(reminder)),
            (recurring, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, ReminderRemovedWithWorkspace>(recurring)),
            (profile, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, RestockProfileRemovedWithWorkspace>(profile)),
            (watch, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, WatchlistEntryRemovedWithWorkspace>(watch)),
            (groups, scenario => scenario.ShouldHaveAppendedEvent<DeleteWorkspace, WatchlistGroupsRemovedWithWorkspace>(groups))
        ];
    }

    sealed class EmptyDirectory(SqliteConnection connection)
        : ForeverAtlasDbContext(new DbContextOptionsBuilder<ForeverAtlasDbContext>().UseSqlite(connection).Options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Ignore<McpWriteProposal>();
            modelBuilder.ApplyConfiguration(new CharacterDirectoryEntryMap());
            modelBuilder.ApplyConfiguration(new ImportBatchMap());
            base.OnModelCreating(modelBuilder);
        }
    }
}
