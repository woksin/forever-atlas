using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_RestockTemplatesSection;

public class when_an_import_names_an_unobserved_item : Specification
{
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var section = new RestockTemplatesSection(Substitute.For<IReadModels>());
        var json = JsonDocument.Parse("""
            [{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"Ore","class":"Warrior","role":null,"items":[{"itemId":2770,"targetQuantity":20,"note":null}],"savedAt":"2031-06-01T10:00:00+00:00"}]
            """).RootElement;
        _plan = section.Restore(json, new() { Workspace = WorkspaceId.New(), Character = _ => null });
    }

    [Fact]
    public void should_refuse_the_template() =>
        _plan.Refusal.ShouldEqual("A restock template is not something Forever Atlas would have exported, so nothing was imported.");
}
