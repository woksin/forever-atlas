using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.Leveling.Backup.for_LevelingTargetsSection;

public class when_two_source_characters_land_on_one_owner : Specification
{
    readonly CharacterId _destination = new(Guid.NewGuid());
    JsonElement _value;
    Exception? _error;

    void Establish() => _value = JsonSerializer.SerializeToElement(new[] {
        new { characterId = Guid.NewGuid(), level = 20, date = "2026-05-05" },
        new { characterId = Guid.NewGuid(), level = 30, date = "2026-06-05" } });
    void Because() => _error = Catch.Exception(() => new LevelingTargetsSection(null!).Restore(_value, BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => _destination)));

    [Fact] public void should_refuse_an_ambiguous_restore() => _error.ShouldBeOfExactType<JsonException>();
}
