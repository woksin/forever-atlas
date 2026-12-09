using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Reserving;
using ForeverAtlas.Goals.Gold.Reserving.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Goals.Gold.Reserving.Backup.for_CharacterGoldReservesSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid Active = new("0d0d0d0d-0000-4000-8000-000000000001");
    static readonly Guid Retired = new("0d0d0d0d-0000-4000-8000-000000000002");
    static readonly Guid Unknown = new("0d0d0d0d-0000-4000-8000-000000000003");
    readonly CharacterId _active = new(Guid.NewGuid());
    readonly CharacterId _retired = new(Guid.NewGuid());
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new { characterId = Active, reserveCopper = 10_000L },
            new { characterId = Retired, reserveCopper = 20_000L },
            new { characterId = Unknown, reserveCopper = 30_000L }
        });
        _restore = new CharacterGoldReservesSection(Substitute.For<IReadModels>()).Restore(value, new BackupRestoreContext
        {
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            Entered = id => id == Active ? _active : id == Retired ? _retired : null,
            IsRetiredHere = character => character == _retired
        });
    }

    [Fact] public void should_set_the_reserve_of_the_active_character_only() =>
        ((CharacterGoldReserveSet)_restore.Events.Single().Event).ReserveCopper.ShouldEqual(10_000L);
    [Fact] public void should_report_one_restored_and_two_skipped() => (_restore.Summaries!.Single().Restored, _restore.Summaries!.Single().Skipped).ShouldEqual((1, 2));
    [Fact] public void should_warn_that_a_character_was_not_found() => _restore.Warnings[WorkspaceImportWarnings.CharacterGoldReserveCharacterNotFound].ShouldEqual(1);
    [Fact] public void should_warn_that_a_character_is_retired() => _restore.Warnings[WorkspaceImportWarnings.CharacterGoldReserveCharacterRetired].ShouldEqual(1);
}
