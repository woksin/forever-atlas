using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Settings.SetupVault.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Settings.SetupVault.Backup.for_AddonSetupVaultSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    AddonSetupVaultSection _section = null!;
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _unknownEntry = null!;
    string? _typedRefusal;
    Exception? _unreadable;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var id = Guid.NewGuid();
        var entry = $$$"""{"id":"{{{id}}}","details":{"name":"Raid","addon":"WeakAuras","profileName":"Main"}}""";
        using var valid = JsonDocument.Parse($"[{entry}]");
        _valid = _section.Restore(valid.RootElement.Clone(), BackupRestoreContext.FromResolver(_workspace, _ => null));
        using var unknown = JsonDocument.Parse($$$"""[{"id":"{{{id}}}","details":{"name":"Raid","addon":"Other","profileName":"Main"}}]""");
        _typedRefusal = _section.Validate(unknown.RootElement.Clone(), BackupValidationPhase.Typed);
        _unknownEntry = _section.Restore(unknown.RootElement.Clone(), BackupRestoreContext.FromResolver(_workspace, _ => null));
        using var extra = JsonDocument.Parse($$$"""[{"id":"{{{id}}}","details":{"name":"Raid","addon":"DBM","profileName":"Main","extra":1}}]""");
        try { _section.Bind(extra.RootElement.Clone(), Json); } catch (JsonException error) { _unreadable = error; }
    }

    [Fact] public void should_restore_one_event_per_entry() => _valid.Events.Count.ShouldEqual(1);

    [Fact] public void should_report_the_restored_entries_as_one_row() => _valid.Summaries!.Single().Restored.ShouldEqual(1);

    [Fact] public void should_refuse_an_invalid_entry_after_binding() => _typedRefusal.ShouldEqual("The file contains invalid or duplicate addon setup entries.");

    [Fact] public void should_refuse_the_whole_import_for_an_invalid_entry() => _unknownEntry.Refusal.ShouldEqual("The addon setup vault section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_refuse_a_member_the_details_do_not_know_as_unreadable() => _unreadable.ShouldNotBeNull();
}
