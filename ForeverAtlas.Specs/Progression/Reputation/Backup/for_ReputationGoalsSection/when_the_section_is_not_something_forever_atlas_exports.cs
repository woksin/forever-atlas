using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Progression.Reputation.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.Reputation.Backup.for_ReputationGoalsSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[null]""", "A reputation goal " + Invalid)]
    [InlineData("""[{"characterId":"00000000-0000-0000-0000-000000000000","faction":529,"target":8,"setAt":"2031-06-01T10:00:00+00:00"}]""", "A reputation goal " + Invalid)]
    [InlineData("""[{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","faction":529,"target":0,"setAt":"2031-06-01T10:00:00+00:00"}]""", "A reputation goal " + Invalid)]
    [InlineData("""[{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","faction":529,"target":8,"setAt":"2031-06-01T10:00:00+00:00"},{"characterId":"0c0c0c0c-0000-4000-8000-000000000001","faction":529,"target":7,"setAt":"2031-06-01T10:00:00+00:00"}]""", "A reputation goal " + Invalid)]
    public void should_refuse_with_the_legacy_text(string json, string expected)
    {
        var plan = new ReputationGoalsSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(expected);
    }
}
