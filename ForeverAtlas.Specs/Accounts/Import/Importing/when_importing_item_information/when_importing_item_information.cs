using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.when_importing_item_information;

public class when_importing_item_information
{
    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    public async Task should_only_append_strictly_newer_observations(int secondsAfterRetained, bool shouldAppend)
    {
        using var scenario = new CommandScenario<ImportAccountExport>();
        var workspace = WorkspaceId.New();
        var retainedAt = new DateTimeOffset(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
        var observation = new ItemInfoObservation(13463, retainedAt.AddSeconds(secondsAfterRetained), "Dreamfoil", 1);
        var item = ItemInfoId.For(workspace, observation.ItemId);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false),
            new WorkspaceItemInfoIndexed([new(item.Value, retainedAt)]));
        var fixture = DemoAccountFixture.Build(retainedAt.AddMinutes(1));
        var export = fixture with { Characters = [fixture.Characters.First()], Items = [observation] };

        var result = await scenario.Execute(new(workspace, export));

        result.ShouldBeSuccessful();
        if (shouldAppend)
        {
            await scenario.ShouldHaveAppendedEvent<ImportAccountExport, ItemInfoObserved>(item,
                fact => fact.WorkspaceId == workspace && fact.Observation == observation);
        }
        else
        {
            scenario.AppendedEvents.Any(fact => fact.Event.Content is ItemInfoObserved).ShouldBeFalse();
        }
    }
}
