using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Inventory.Restock.Templates.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_RestockTemplatesSection;

public class when_a_merge_restores_templates_and_one_names_an_unobserved_item : Specification
{
    static readonly Guid Complete = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Partial = new("0c0c0c0c-0000-4000-8000-000000000002");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var section = new RestockTemplatesSection(Substitute.For<IReadModels>());
        var json = JsonDocument.Parse($$"""
            [
              {"id":"{{Complete:D}}","name":"Herbs","class":"Druid","role":null,"items":[{"itemId":2447,"targetQuantity":20,"note":null}],"savedAt":"2031-06-01T10:00:00+00:00"},
              {"id":"{{Partial:D}}","name":"Ore","class":"Warrior","role":null,"items":[{"itemId":2770,"targetQuantity":20,"note":null}],"savedAt":"2031-06-01T10:00:00+00:00"}
            ]
            """).RootElement;
        _plan = section.Restore(json, new() { Workspace = _workspace, IsMerge = true, Character = _ => null, ItemInfo = id => id == 2447 });
    }

    [Fact]
    public void should_record_only_the_complete_template() =>
        _plan.Events.Select(@event => @event.Event).OfType<RestockTemplateSaved>().Select(saved => saved.Name).ShouldEqual(["Herbs"]);

    [Fact]
    public void should_leave_the_other_template_out_with_the_catalog_warning() =>
        (_plan.Skipped, _plan.MissingReferenceCode).ShouldEqual((1, WorkspaceImportWarnings.RestockTemplateItemNotInCatalog));
}
