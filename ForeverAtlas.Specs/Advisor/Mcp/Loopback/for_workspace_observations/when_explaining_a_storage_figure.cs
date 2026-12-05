using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Advisor.Tools.WorkspaceReads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_explaining_a_storage_figure : given.two_workspaces
{
    const int Item = 81501;
    FigureExplanation _own = null!;
    FigureExplanation _other = null!;
    FigureExplanation _missing = null!;

    void Establish()
    {
        Rows(new WorkspaceContents(_granted, false, [_ownCharacter.Value], []),
            new WorkspaceContents(_foreign, false, [_foreignCharacter.Value], []));
        Rows(Character(_ownCharacter, _granted, "Alpha"), Character(_foreignCharacter, _foreign, "Beta"));
        Rows<CharacterStorageCapacity>();
        Rows(new ItemInfo(new(Guid.NewGuid()), _granted, new(Item, _observedAt, "Scrap", Quality: 0, VendorSellCopper: 1)),
            new ItemInfo(new(Guid.NewGuid()), _foreign, new(Item, _observedAt, "Other scrap", Quality: 0, VendorSellCopper: 20)));
    }

    async Task Because()
    {
        _own = await Call(tools => tools.ExplainFigure($"storage-advice:{_ownCharacter.Value:D}:vendor:{Item}", default));
        _other = await Call(tools => tools.ExplainFigure($"storage-advice:{_foreignCharacter.Value:D}:vendor:{Item}", default));
        _missing = await Call(tools => tools.ExplainFigure($"storage-advice:{Guid.NewGuid():D}:vendor:{Item}", default));
    }

    [Fact]
    public void should_explain_the_granted_workspaces_vendor_value()
    {
        _own.Knowledge.ShouldEqual(Knowledge.Known);
        var inputs = JsonSerializer.SerializeToElement(_own.Inputs, JsonSerializerOptions.Web);
        (inputs.GetProperty("quantity").GetInt64(), inputs.GetProperty("unitCopper").GetInt64(), inputs.GetProperty("valueCopper").GetInt64())
            .ShouldEqual((2L, 1L, 2L));
    }

    [Fact]
    public void should_report_the_age_of_the_observed_catalog_value()
    {
        var catalog = _own.UntrustedSources.Last();
        (catalog.NewestObservedAt, catalog.NewestAgeSeconds).ShouldEqual(((DateTimeOffset?)_observedAt, (double?)TimeSpan.FromHours(3).TotalSeconds));
    }

    [Fact]
    public void should_not_distinguish_a_foreign_figure_from_a_missing_one()
    {
        _other.Knowledge.ShouldEqual(Knowledge.Unknown);
        _other.Reason.ShouldEqual(_missing.Reason);
        _other.Inputs.ShouldBeNull();
        _other.UntrustedSources.Length.ShouldEqual(0);
    }

    static CharacterDetail Character(CharacterId id, WorkspaceId workspace, string name) =>
        new(id, workspace, name, null, null, 42, null, GameRegion.Unknown, GameRuleset.Unknown, _observedAt, false, [],
            Bags: new(SectionCompleteness.Complete, _observedAt, [new(Item, "bag:0:1", 2)]));
}
