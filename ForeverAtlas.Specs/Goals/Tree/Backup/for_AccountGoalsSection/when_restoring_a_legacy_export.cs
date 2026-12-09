using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Goals.Tree.Backup.for_AccountGoalsSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid Known = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unknown = new("0c0c0c0c-0000-4000-8000-000000000002");
    static readonly Guid Root = new("0c0c0c0c-0000-4000-8000-000000000011");
    static readonly Guid Child = new("0c0c0c0c-0000-4000-8000-000000000012");
    static readonly Guid Lost = new("0c0c0c0c-0000-4000-8000-000000000013");
    static readonly Guid Waiting = new("0c0c0c0c-0000-4000-8000-000000000014");
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var section = new AccountGoalsSection(Substitute.For<IReadModels>());
        var value = JsonSerializer.SerializeToElement(new[]
        {
            Goal(Root, "Raid ready", Known, null, []),
            Goal(Child, "Flasks", Known, Root, []),
            Goal(Lost, "Alt gear", Unknown, null, []),
            Goal(Waiting, "Then this", Known, null, [Lost])
        });
        _restore = section.Restore(value, new BackupRestoreContext
        {
            Json = BackupJson.Options,
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            RawCharacter = id => id == Known ? _destination : null
        });
    }

    static object Goal(Guid id, string name, Guid owner, Guid? parent, Guid[] dependsOn) => new
    {
        id, name, target = new { measure = "Manual" }, owners = new[] { owner }, deadline = (string?)null, parentId = parent, dependsOn,
        definedAt = "2031-06-01T10:00:00+00:00", markedDoneAt = (string?)null
    };

    [Fact] public void should_report_the_goals_restored_and_left_out_as_its_own_row() => _restore.Summaries!.Single().ShouldEqual(new BackupSectionSummary("accountGoals", 2, 2));
    [Fact] public void should_count_the_goal_of_an_unmapped_character() => _restore.Warnings[WorkspaceImportWarnings.GoalCharacterNotFound].ShouldEqual(1);
    [Fact] public void should_leave_out_the_goal_that_waits_on_a_left_out_goal() => _restore.Warnings[WorkspaceImportWarnings.AccountGoalLinkedToLeftOut].ShouldEqual(1);
    [Fact] public void should_publish_the_restored_goals_for_the_place_notes() => _restore.Published.Keys.Order().ShouldEqual(new[] { Root.ToString("N"), Child.ToString("N") }.Order());
    [Fact] public void should_define_only_the_restored_goals() => _restore.Events.Count.ShouldEqual(2);
}
