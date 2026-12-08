using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Goals.Gold.Reserving.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Goals.Gold.Reserving.Backup.for_CharacterGoldReservesSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "The character gold reserves section is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[{"characterId":"00000000-0000-0000-0000-000000000000","reserveCopper":1}]""")]
    [InlineData("""[{"characterId":"0d0d0d0d-0000-4000-8000-000000000001","reserveCopper":null}]""")]
    [InlineData("""[{"characterId":"0d0d0d0d-0000-4000-8000-000000000001","reserveCopper":-1}]""")]
    [InlineData("""[{"characterId":"0d0d0d0d-0000-4000-8000-000000000001","reserveCopper":1},{"characterId":"0d0d0d0d-0000-4000-8000-000000000001","reserveCopper":2}]""")]
    public void should_refuse_with_the_legacy_text(string json)
    {
        var plan = new CharacterGoldReservesSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(Invalid);
    }
}
