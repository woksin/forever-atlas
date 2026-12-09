using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.GoalSetting.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Gear.GoalSetting.Backup.for_GearUpgradeGoalsSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid Known = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unknown = new("0c0c0c0c-0000-4000-8000-000000000002");
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var section = new GearUpgradeGoalsSection(Substitute.For<IReadModels>());
        var value = JsonSerializer.SerializeToElement(new[] { Goal(Known), Goal(Unknown) });
        _restore = section.Restore(value, new BackupRestoreContext
        {
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            RawCharacter = id => id == Known ? _destination : null
        });
    }

    static object Goal(Guid character) => new { characterId = character, slot = 1, itemId = 1234, pathKey = (string?)null, setAt = "2031-06-01T10:00:00+00:00" };

    [Fact] public void should_restore_the_goal_of_a_mapped_character_when_it_was_set() =>
        _restore.Events.Single().Occurred.ShouldEqual(DateTimeOffset.Parse("2031-06-01T10:00:00+00:00"));
    [Fact] public void should_record_the_goal_on_the_mapped_character() => _restore.Events.Single().EventSourceId.Value.ShouldEqual(_destination.ToString());
    [Fact] public void should_record_the_goal_as_the_screen_does() => (_restore.Events.Single().Event is GearUpgradeGoalSet).ShouldBeTrue();
    [Fact] public void should_report_one_restored_and_one_skipped() => (_restore.Summaries!.Single().Restored, _restore.Summaries!.Single().Skipped).ShouldEqual((1, 1));
    [Fact] public void should_warn_once_for_the_skipped_goal() => _restore.Warnings[WorkspaceImportWarnings.GoalCharacterNotFound].ShouldEqual(1);
}
