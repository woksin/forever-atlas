using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WeekPlan.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.Backup.for_WeekBlocksSection;

public class when_restoring_blocks_for_characters_that_cannot_hold_them : Specification
{
    BackupSectionPlan _plan = null!;

    void Because()
    {
        var unknown = Guid.NewGuid();
        var retired = Guid.NewGuid();
        var kept = Guid.NewGuid();
        var retiredHere = CharacterId.New();
        var keptHere = CharacterId.New();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new ConceptAsJsonConverterFactory());
        static object Block(Guid? character) => new
        {
            id = Guid.NewGuid(), characterId = character, kind = "farm", title = "Farm", day = "2026-01-05", startMinute = 600,
            minutes = 60, source = "manual", placedAt = "2026-01-01T00:00:00Z"
        };
        var value = JsonSerializer.SerializeToElement(new[] { Block(unknown), Block(retired), Block(kept), Block(null) });
        _plan = new WeekBlocksSection(null!).Restore(value, new BackupRestoreContext
        {
            Workspace = WorkspaceId.New(),
            IsMerge = true,
            Character = _ => null,
            Entered = id => id == retired ? retiredHere : id == kept ? keptHere : null,
            IsRetiredHere = id => id == retiredHere,
            Json = json
        });
    }

    [Fact] public void should_report_one_row_with_both_skips() => _plan.Summaries!.Single().ShouldEqual(new BackupSectionSummary("weekBlocks", 2, 2));
    [Fact] public void should_warn_once_for_the_unknown_character() => _plan.Warnings[WorkspaceImportWarnings.WeekBlockCharacterNotFound].ShouldEqual(1);
    [Fact] public void should_warn_once_for_the_retired_character() => _plan.Warnings[WorkspaceImportWarnings.WeekBlockCharacterRetired].ShouldEqual(1);
    [Fact] public void should_leave_the_legacy_warning_unused() => _plan.Skipped.ShouldEqual(0);
}
