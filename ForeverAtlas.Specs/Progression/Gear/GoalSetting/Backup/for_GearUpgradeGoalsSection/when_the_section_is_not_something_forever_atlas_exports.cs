using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Progression.Gear.GoalSetting.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.Gear.GoalSetting.Backup.for_GearUpgradeGoalsSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "A gear upgrade goal is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[{"characterId":"00000000-0000-0000-0000-000000000000","slot":1,"itemId":1234,"setAt":"2031-06-01T10:00:00+00:00"}]""")]
    [InlineData("""[{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","slot":1,"itemId":0,"setAt":"2031-06-01T10:00:00+00:00"}]""")]
    [InlineData("""[{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","slot":1,"itemId":1234,"setAt":"2031-06-01T10:00:00+00:00"},{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","slot":1,"itemId":1234,"setAt":"2031-06-01T10:00:00+00:00"}]""")]
    [InlineData("[null]")]
    public void should_refuse_with_the_legacy_text(string json)
    {
        var plan = new GearUpgradeGoalsSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(Invalid);
    }
}
