using System.Text.Json;
using Cratis.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.SoftReserves.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.SoftReserves.Backup.for_SoftReservesSection;

public class when_restoring_reserves_for_items_the_catalog_lacks : Specification
{
    BackupSectionPlan _import = null!;
    BackupSectionPlan _merge = null!;

    void Because()
    {
        var owner = Guid.NewGuid();
        var here = CharacterId.New();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        json.Converters.Add(new ConceptAsJsonConverterFactory());
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new
            {
                details = new { key = new { ownerId = owner, weekOf = "2026-01-05T00:00:00Z", raid = "Naxx", itemId = 1234, itemName = (string?)null }, raidOn = "2026-01-06T00:00:00Z" },
                notedAt = "2026-01-01T00:00:00Z"
            }
        });
        BackupRestoreContext Context(bool merge) => new()
        {
            Workspace = WorkspaceId.New(), IsMerge = merge, Character = _ => null, Entered = id => id == owner ? here : null, Json = json
        };
        var section = new SoftReservesSection(null!);
        _import = section.Restore(value, Context(false));
        _merge = section.Restore(value, Context(true));
    }

    [Fact] public void should_refuse_a_new_import() => _import.Refusal.ShouldEqual("A soft reserve item is not something Forever Atlas would have exported, so nothing was imported.");
    [Fact] public void should_leave_the_entry_out_of_a_merge() => _merge.Events.ShouldBeEmpty();
    [Fact] public void should_count_the_entry_as_skipped_in_a_merge() => _merge.Summaries!.Single().Skipped.ShouldEqual(1);
    [Fact] public void should_not_warn_in_a_merge() => _merge.Warnings.ShouldBeEmpty();
}
