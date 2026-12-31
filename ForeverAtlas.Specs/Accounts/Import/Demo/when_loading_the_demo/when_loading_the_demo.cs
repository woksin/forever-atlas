using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.when_loading_the_demo;

public class when_loading_the_demo : Specification
{
    readonly CommandScenario<LoadDemoWorkspace> _scenario = new();
    readonly DateTimeOffset _now = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Clock(_now);
        _scenario.PinGeneratedValue("id", _workspace);
        _scenario.Services.AddSingleton<IInstancesOf<IDemoSeed>>(new KnownInstancesOf<IDemoSeed>(all_demo_seeds.Create()));
    }

    async Task Because() => _result = await _scenario.Execute(new());

    void Destroy() => _scenario.Dispose();

    [Fact]
    public void should_accept_loading_demo() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_label_the_workspace_as_demo() => _scenario.ShouldHaveAppendedEvent<LoadDemoWorkspace, WorkspaceCreated>(
        _workspace, fact => fact.IsDemo);

    [Fact]
    public void should_label_the_import_as_demo() => _scenario.AppendedEvents.Select(entry => entry.Event.Content)
        .OfType<AccountExportImported>().Single().IsDemo.ShouldBeTrue();

    [Fact]
    public void should_record_three_labelled_demo_characters() => _scenario.AppendedEvents.Select(entry => entry.Event.Content)
        .OfType<CharacterObserved>().Select(fact => (fact.Name.Value, fact.IsDemo)).ToArray()
        .ShouldEqual(new[] { ("Demo Aster", true), ("Demo Ember", true), ("Demo Quill", true) });

    [Fact]
    public void should_record_one_unknown_bank() => _scenario.AppendedEvents.Select(entry => entry.Event.Content)
        .OfType<InventorySectionObserved>().Count(fact => fact.Container == InventoryContainer.Bank && fact.Completeness == SectionCompleteness.Unknown)
        .ShouldEqual(1);

    [Fact]
    public void should_name_the_mailed_cloth_in_the_demo_workspace_only() => _scenario.AppendedEvents.Select(entry => entry.Event.Content)
        .OfType<ItemInfoObserved>().Where(fact => fact.Observation.Name == "Silk Cloth").Select(fact => (fact.WorkspaceId, fact.Observation.ItemId))
        .ShouldContainOnly((_workspace, 4306));

    [Fact]
    public void should_keep_the_name_out_of_the_importable_sample() => DemoAccountFixture.Build(_now).Items.ShouldBeNull();

    [Fact]
    public void should_leave_one_character_stale() => _scenario.AppendedEvents.Select(entry => entry.Event.Content)
        .OfType<CharacterObserved>().Single(fact => fact.ObservedAt < _now.AddDays(-7)).Name.Value.ShouldEqual("Demo Quill");
}
