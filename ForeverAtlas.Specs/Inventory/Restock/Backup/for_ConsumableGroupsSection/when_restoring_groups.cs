using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_ConsumableGroupsSection;

public class when_restoring_groups : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _overlapping = null!;

    void Because()
    {
        var section = new ConsumableGroupsSection(Substitute.For<IReadModels>());
        var context = new BackupRestoreContext { Workspace = _workspace, Character = _ => null };
        _valid = section.Restore(JsonDocument.Parse("""[{"id":"0d0d0d0d-0000-4000-8000-000000000001","name":" Potions ","itemIds":[11,10]}]""").RootElement, context);
        _overlapping = section.Restore(JsonDocument.Parse("""
            [{"id":"0d0d0d0d-0000-4000-8000-000000000001","name":"Potions","itemIds":[10,11]},
             {"id":"0d0d0d0d-0000-4000-8000-000000000002","name":"Elixirs","itemIds":[11,12]}]
            """).RootElement, context);
    }

    [Fact]
    public void should_record_the_group_trimmed_with_sorted_members() =>
        (((ConsumableGroupSaved)_valid.Events.Single().Event).Group is var group ? (group.Name, string.Join(',', group.ItemIds)) : default).ShouldEqual(("Potions", "10,11"));

    [Fact]
    public void should_refuse_groups_that_share_a_member() =>
        _overlapping.Refusal.ShouldEqual("The consumable substitution groups section is not something Forever Atlas would have exported, so nothing was imported.");
}
