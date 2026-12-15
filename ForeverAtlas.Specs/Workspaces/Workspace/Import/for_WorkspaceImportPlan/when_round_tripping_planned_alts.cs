using System.Text;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.PlannedAlts;
using ForeverAtlas.Characters.PlannedAlts.Backup;
using ForeverAtlas.Characters.PlannedAlts.Linking;
using ForeverAtlas.Characters.PlannedAlts.Planning;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_round_tripping_planned_alts : given.an_exported_workspace
{
    readonly WorkspaceId _source = WorkspaceId.New();
    readonly PlannedAltId _banker = new(Guid.NewGuid());
    readonly PlannedAltId _farmer = new(Guid.NewGuid());
    readonly PlannedAltIntent _intent = new(new("Mage"), new("Human"), new("Alliance"), new("Nordanaar"),
        PlannedAltPurpose.Crafter, new("alchemy"), null, new("Quill"), new("Farm on weekends"));
    PlannedAltsSection _section = null!;

    void Establish()
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<PlannedAltBook>(_source.Value)
            .Returns(Task.FromResult<PlannedAltBook?>(new(_source, [new(_banker, _intent, new(OldBankerId)), new(_farmer, _intent)])));
        _section = new(models);
        _export = _export with { CharacterIdentityDecisions = new(null, null, [new(OldBankerId, ObservedAt)]) };
    }

    async Task Because()
    {
        if (await _section.Capture(new(_source, [new(OldBankerId, true)], new HashSet<Guid> { OldBankerId }, BackupAudience.StoredBackup, false, Options),
                TestContext.Current.CancellationToken) is { } value)
            _export.FeatureSections.Add(_section.Name, value);

        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(_export, Options));
        if (WorkspaceImportFile.Read(content, Options, out _refusal, BackupOwnerCatalog.With([_section])) is { } document)
            _plan = WorkspaceImportPlan.Build(document, "Restored", out _refusal);
    }

    [Fact]
    public void should_restore_the_linked_and_unlinked_plans_with_their_intent() =>
        Recorded<AltPlanned>().ShouldContainOnly(new AltPlanned(_plan!.WorkspaceId, _banker, _intent), new AltPlanned(_plan.WorkspaceId, _farmer, _intent));

    [Fact]
    public void should_keep_the_link_to_the_remapped_archived_character()
    {
        RecordedFor<CharacterArchived>().Single().EventSourceId.Value.ShouldEqual(NewBankerId.Value.ToString());
        Recorded<PlannedAltLinkedToCharacter>().Single().ShouldEqual(new(_plan!.WorkspaceId, _banker, NewBankerId));
    }
}
