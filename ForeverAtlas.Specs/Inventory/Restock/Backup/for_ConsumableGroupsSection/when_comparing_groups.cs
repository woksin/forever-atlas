using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Restock.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Inventory.Restock.Backup.for_ConsumableGroupsSection;

public class when_comparing_groups_that_share_a_member_with_the_destination : Specification
{
    BackupMatch[] _rows = [];

    void Because()
    {
        var section = new ConsumableGroupsSection(Substitute.For<IReadModels>());
        var value = JsonDocument.Parse("""[{"id":"0d0d0d0d-0000-4000-8000-000000000001","name":"Potions","itemIds":[10,11]}]""").RootElement;
        var entries = section.Preview(value, BackupPreviewSide.Empty);
        var rows = new BackupMatchRows([new(entries[0], null, BackupMatchState.New)], [], _ => new(false, null, false), WorkspaceId.New(), string.Empty)
        {
            Destination = new[] { new ConsumableGroup(new(Guid.NewGuid()), "Elixirs", [11, 12]) }
        };
        section.Matched("consumableGroups", rows);
        _rows = [.. rows.Rows];
    }

    [Fact]
    public void should_show_the_group_as_differing() => _rows.Single().State.ShouldEqual(BackupMatchState.Conflicting);
}
