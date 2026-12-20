using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.GuildBank.Changes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Inventory.GuildBank.for_GuildBankTabHistory;

public class when_retaining_tab_readings : Specification
{
    [Fact]
    public async Task should_report_one_reading_when_imported_twice()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        await Index(scenario, workspace, character);
        await scenario.Given.ForEventSource(character).Events(Reading(workspace, "Guild", 1), Reading(workspace, "Guild", 1));

        var tab = (await Read(scenario, workspace)).Single();

        tab.Readings.Single().At.ShouldEqual(At(1));
        tab.Readings.Single().ComparedWith.ShouldBeNull();
    }

    [Fact]
    public async Task should_keep_only_the_latest_twenty_readings_per_tab()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        await Index(scenario, workspace, character);
        foreach (var day in Enumerable.Range(1, 24).Reverse())
            await scenario.Given.ForEventSource(character).Events(Reading(workspace, "Guild", day));

        var tab = (await Read(scenario, workspace)).Single();
        tab.Readings.Select(row => row.At).ShouldEqual(Enumerable.Range(5, 20).Reverse().Select(At));
    }

    [Fact]
    public async Task should_purge_the_removed_workspaces_character_history_and_leave_another_workspace_intact()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var otherWorkspace = WorkspaceId.New();
        var character = CharacterId.New();
        var other = CharacterId.New();
        await Index(scenario, workspace, character);
        await Index(scenario, otherWorkspace, other);
        await scenario.Given.ForEventSource(character).Events(Reading(workspace, "Guild", 1));
        await scenario.Given.ForEventSource(other).Events(Reading(otherWorkspace, "Guild", 2));
        (await Read(scenario, workspace)).Single().Readings.Single().At.ShouldEqual(At(1));

        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        (await Read(scenario, workspace)).ShouldBeEmpty();
        await scenario.Given.ForEventSource(character).Events(new CharacterRemovedWithWorkspace());

        (await scenario.ReadModels.GetInstanceById<GuildBankTabHistory>(character.Value)).ShouldBeNull();
        (await Read(scenario, otherWorkspace)).Single().Readings.Single().At.ShouldEqual(At(2));
    }

    [Fact]
    public async Task should_not_compare_readings_from_different_guilds()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        await Index(scenario, workspace, character);
        var stream = scenario.Given.ForEventSource(character);
        await stream.Events(Reading(workspace, "First guild", 1), Reading(workspace, "Other guild", 2), Reading(workspace, "First guild", 3));

        var tabs = (await Read(scenario, workspace)).ToDictionary(tab => tab.GuildName);

        tabs["First guild"].Readings.Select(row => (row.At, row.ComparedWith)).ShouldEqual([(At(3), At(1)), (At(1), null)]);
        tabs["Other guild"].Readings.Single().ComparedWith.ShouldBeNull();
    }

    [Fact]
    public async Task should_keep_same_named_guild_tabs_separate_for_different_characters()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var other = CharacterId.New();
        await Index(scenario, workspace, character, other);
        await scenario.Given.ForEventSource(character).Events(Reading(workspace, "Guild", 1), Reading(workspace, "Guild", 3));
        await scenario.Given.ForEventSource(other).Events(Reading(workspace, "Guild", 2), Reading(workspace, "Guild", 4));

        var timelines = (await Read(scenario, workspace)).ToDictionary(tab => tab.CharacterId);

        timelines.Count.ShouldEqual(2);
        timelines[character].Readings.Select(row => (row.At, row.ComparedWith)).ShouldEqual([(At(3), At(1)), (At(1), null)]);
        timelines[other].Readings.Select(row => (row.At, row.ComparedWith)).ShouldEqual([(At(4), At(2)), (At(2), null)]);
    }

    static async Task Index(EventScenario scenario, WorkspaceId workspace, params CharacterId[] characters) =>
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceImportIndexed(ImportBatchId.New(), [.. characters.Select(id => id.Value)]));

    static Task<IEnumerable<GuildBankTabChanges>> Read(EventScenario scenario, WorkspaceId workspace) =>
        GuildBankTabChanges.GuildBankChangesInWorkspace(workspace, scenario.ReadModels).FirstAsync().ToTask(TestContext.Current.CancellationToken);

    static DateTimeOffset At(int day) => DateTimeOffset.UnixEpoch.AddDays(day);

    static GuildBankTabsObserved Reading(WorkspaceId workspace, string guild, int day) =>
        new(workspace, ImportBatchId.New(), new(ExportedGuildBank.CurrentVersion, SectionCompleteness.Partial, At(day).AddHours(1), guild,
            [new(1, "Materials", At(day), [new(1, 100, day)])]));
}
