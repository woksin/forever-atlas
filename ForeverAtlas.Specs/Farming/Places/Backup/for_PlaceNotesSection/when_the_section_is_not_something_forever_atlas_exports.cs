using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Farming.Places.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Farming.Places.Backup.for_PlaceNotesSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","details":{"zone":"Elwynn","note":"Hi"},"savedAt":"2031-06-01T10:00:00+00:00"}]""", "A place note " + Invalid)]
    [InlineData("""[{"id":"0b0b0b0b-0000-4000-8000-000000000001","details":{"zone":"Elwynn","note":" "},"savedAt":"2031-06-01T10:00:00+00:00"}]""", "A place note " + Invalid)]
    [InlineData("""[{"id":"0b0b0b0b-0000-4000-8000-000000000001","details":{"zone":"Elwynn","note":"Hi","attachment":{"kind":1,"key":"0b0b0b0b-0000-4000-8000-0000000000aa"}},"savedAt":"2031-06-01T10:00:00+00:00"}]""", "A place note names a goal that is not in the file.")]
    public void should_refuse_with_the_legacy_text(string json, string expected)
    {
        var plan = new PlaceNotesSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupJson.RestoreContext(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(expected);
    }
}
