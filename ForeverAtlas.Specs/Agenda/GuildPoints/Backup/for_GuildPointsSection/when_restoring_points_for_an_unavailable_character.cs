using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Agenda.GuildPoints.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Agenda.GuildPoints.Backup.for_GuildPointsSection;

public class when_restoring_points_for_an_unavailable_character : Specification
{
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new ConceptAsJsonConverterFactory());
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new { balance = new { ownerId = Guid.NewGuid(), guild = "Pals", kind = 0, value = 12.5m }, typedAt = "2026-01-01T00:00:00Z" }
        });
        _plan = new GuildPointsSection(null!).Restore(value, new BackupRestoreContext { Workspace = WorkspaceId.New(), Character = _ => null, Json = json });
    }

    [Fact] public void should_restore_nothing() => _plan.Events.ShouldBeEmpty();
    [Fact] public void should_count_the_entry_as_skipped() => _plan.Skipped.ShouldEqual(1);
    [Fact] public void should_warn_that_the_character_is_unavailable() => _plan.MissingReferenceCode.ShouldEqual(WorkspaceImportWarnings.GuildPointsCharacterUnavailable);
}
