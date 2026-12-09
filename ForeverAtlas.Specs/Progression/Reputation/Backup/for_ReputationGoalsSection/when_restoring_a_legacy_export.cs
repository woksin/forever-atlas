using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Reputation.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Reputation.Backup.for_ReputationGoalsSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid Known = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unknown = new("0c0c0c0c-0000-4000-8000-000000000002");
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var value = JsonSerializer.SerializeToElement(new[]
        {
            new { characterId = Known, faction = 529, target = 8, setAt = "2031-06-01T10:00:00+00:00" },
            new { characterId = Unknown, faction = 529, target = 8, setAt = "2031-06-01T10:00:00+00:00" }
        });
        _restore = new ReputationGoalsSection(Substitute.For<IReadModels>()).Restore(value, new BackupRestoreContext
        {
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            RawCharacter = id => id == Known ? _destination : null
        });
    }

    [Fact] public void should_restore_the_goal_of_a_known_character() => _restore.Events.Count.ShouldEqual(1);
    [Fact] public void should_record_the_goal_when_it_was_set() => _restore.Events[0].Occurred.ShouldEqual(DateTimeOffset.Parse("2031-06-01T10:00:00+00:00"));
    [Fact] public void should_report_one_restored_and_one_skipped() => (_restore.Summaries!.Single().Restored, _restore.Summaries!.Single().Skipped).ShouldEqual((1, 1));
    [Fact] public void should_warn_once_per_skipped_goal() => _restore.Warnings[WorkspaceImportWarnings.GoalCharacterNotFound].ShouldEqual(1);
}
