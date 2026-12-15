using System.Text;
using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.PlannedAlts;
using ForeverAtlas.Characters.PlannedAlts.Backup;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_importing_a_planned_alt_linked_to_an_unknown_character : given.an_exported_workspace
{
    readonly PlannedAltId _plan_id = new(Guid.NewGuid());
    readonly PlannedAltIntent _intent = new(new("Mage"), new("Human"), new("Alliance"), new("Nordanaar"),
        PlannedAltPurpose.Crafter, new("alchemy"), null, null, null);
    PlannedAltsSection _section = null!;

    void Establish()
    {
        _section = new(Substitute.For<IReadModels>());
        PlannedAltEntry[] entries = [new(_plan_id, _intent, new(Guid.NewGuid()))];
        _export.FeatureSections.Add(_section.Name, JsonSerializer.SerializeToElement(entries, Options));
    }

    void Because()
    {
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(_export, Options));
        if (WorkspaceImportFile.Read(content, Options, out _refusal, BackupOwnerCatalog.With([_section])) is { } document)
            _plan = WorkspaceImportPlan.Build(document, "Restored", out _refusal);
    }

    [Fact] public void should_not_refuse_the_import() => _refusal.ShouldBeNull();

    [Fact]
    public void should_restore_the_plan() =>
        Recorded<AltPlanned>().ShouldContainOnly(new AltPlanned(_plan!.WorkspaceId, _plan_id, _intent));

    [Fact] public void should_not_restore_the_link() => Recorded<PlannedAltLinkedToCharacter>().ShouldBeEmpty();
}
