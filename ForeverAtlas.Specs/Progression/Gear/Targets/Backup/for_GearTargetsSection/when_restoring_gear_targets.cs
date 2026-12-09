using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Gear.Targets.Backup.for_GearTargetsSection;

public class when_restoring_gear_targets : Specification
{
    static readonly Guid Active = new("0e0e0e0e-0000-4000-8000-000000000001");
    static readonly Guid Away = new("0e0e0e0e-0000-4000-8000-000000000002");
    readonly GearTargetsSection _section = new(null!);
    BackupSectionPlan _plan = null!;
    BackupSectionPlan _duplicate = null!;
    BackupSectionPlan _badSlot = null!;

    static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    void Because()
    {
        var workspace = WorkspaceId.New();
        var active = new CharacterId(Active);
        CharacterId Resolve(Guid id) => id == Active ? active : new CharacterId(Away);
        var context = new BackupRestoreContext
        {
            Workspace = workspace,
            Character = Resolve,
            Entered = Resolve,
            IsActiveOwner = owner => owner == active
        };
        _plan = _section.Restore(Parse($$"""
            [{"characterId":"{{Active}}","slot":1,"itemId":100},
             {"characterId":"{{Away}}","slot":1,"itemId":100}]
            """), context);
        _duplicate = _section.Restore(Parse($$"""
            [{"characterId":"{{Active}}","slot":1,"itemId":100},{"characterId":"{{Active}}","slot":1,"itemId":100}]
            """), context);
        _badSlot = _section.Restore(Parse($$"""[{"characterId":"{{Active}}","slot":0,"itemId":100}]"""), context);
    }

    [Fact]
    public void should_restore_only_the_targets_of_an_active_owner() =>
        (_plan.Events.Count, _plan.Summaries!.Single().Restored, _plan.Summaries!.Single().Skipped).ShouldEqual((1, 1, 1));

    [Fact]
    public void should_warn_once_per_unavailable_character() =>
        _plan.Warnings.Single().ShouldEqual(new KeyValuePair<string, int>(WorkspaceImportWarnings.GearTargetCharacterUnavailable, 1));

    [Fact]
    public void should_refuse_a_repeated_target() =>
        _duplicate.Refusal.ShouldEqual("The gear targets section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_a_slot_that_is_not_equipment() =>
        _badSlot.Refusal.ShouldEqual("The gear targets section is not something Forever Atlas would have exported, so nothing was imported.");
}
