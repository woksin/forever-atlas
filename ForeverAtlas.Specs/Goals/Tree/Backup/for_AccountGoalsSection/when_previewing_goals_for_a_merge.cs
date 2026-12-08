using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Goals.Tree.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Goals.Tree.Backup.for_AccountGoalsSection;

public class when_previewing_goals_for_a_merge : Specification
{
    static readonly Guid Root = new("0c0c0c0c-0000-4000-8000-000000000011");
    static readonly Guid Child = new("0c0c0c0c-0000-4000-8000-000000000012");
    BackupEntry[] _rows = [];

    void Because()
    {
        var value = JsonSerializer.SerializeToElement(new object[]
        {
            new { id = Root, name = " Raid  ready ", target = new { measure = "Manual" }, owners = Array.Empty<Guid>(), dependsOn = Array.Empty<Guid>(), definedAt = "2031-06-01T10:00:00+00:00" },
            new { id = Child, name = "Flasks", target = new { measure = "Manual" }, owners = Array.Empty<Guid>(), parentId = Root, dependsOn = Array.Empty<Guid>(), definedAt = "2031-06-01T10:00:00+00:00" }
        });
        _rows = new AccountGoalsSection(Substitute.For<IReadModels>()).Preview(value, BackupJson.PreviewSide);
    }

    [Fact] public void should_key_a_root_goal_by_its_normalised_name() => _rows[0].Key.ShouldEqual("RAID READY");
    [Fact] public void should_key_a_child_by_the_chain_of_names_from_the_root() => _rows[1].Key.ShouldEqual("RAID READY\u001fFLASKS");
    [Fact] public void should_not_place_goals_on_a_character() => _rows.All(row => row.Character is null).ShouldBeTrue();
}
