using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Inventory.GuildBank.Changes;
using ForeverAtlas.Inventory.GuildBank.Changes.Demo;
using ForeverAtlas.Inventory.GuildBank.Reference;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Inventory.GuildBank.Changes.Demo.for_GuildBankChangesDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    readonly EventScenario _scenario = new();
    GuildBankTabChanges _changes = null!;
    CharacterGuildBank _reference = null!;

    async Task Because()
    {
        await _scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated("Demo workspace", true),
            WorkspaceImportIndexed.For(workspace, export).Event);
        foreach (var entry in await new GuildBankChangesDemoSeed().Seed(context))
            await _scenario.Given.ForEventSource(entry.EventSourceId).Events(entry.Event);

        var cancellation = TestContext.Current.CancellationToken;
        _changes = (await GuildBankTabChanges.GuildBankChangesInWorkspace(workspace, _scenario.ReadModels).FirstAsync().ToTask(cancellation)).Single();
        _reference = (await CharacterGuildBank.GuildBankInWorkspace(workspace, _scenario.ReadModels).FirstAsync().ToTask(cancellation)).Single();
    }

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_show_additions_removals_and_count_changes_between_readings() =>
        _changes.Readings.First().Changes.ShouldEqual(
            [new(SilkCloth, 8), new(BoltOfMageweave, -2), new(DemoObservations.HealingTonic, 4)]);

    [Fact]
    public void should_show_the_latest_reading_in_the_reference_panel() =>
        _reference.Reading.Tabs.Single().ObservedAt.ShouldEqual(_changes.Readings.First().At);
}
