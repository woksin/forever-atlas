using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Goals.Gold.Backup;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Goals.Gold.Backup.for_GoldGoalsSection;

public class when_previewing_goals_for_a_merge : Specification
{
    BackupEntry[] _rows = [];

    void Because()
    {
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new { id = Guid.NewGuid(), name = "  Mount   fund ", targetCopper = 10L, paceWindowDays = 14, setAt = "2031-06-01T10:00:00+00:00" }
        });
        _rows = new GoldGoalsSection(Substitute.For<IReadModels>()).Preview(value, BackupPreviewSide.Empty);
    }

    [Fact] public void should_key_the_goal_by_its_name_without_case_or_spacing() => _rows.Single().Key.ShouldEqual("MOUNT FUND");
    [Fact] public void should_not_place_the_goal_on_a_character() => _rows.Single().Character.ShouldBeNull();
}
