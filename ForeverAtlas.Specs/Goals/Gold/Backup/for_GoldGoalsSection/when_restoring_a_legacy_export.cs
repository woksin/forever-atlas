using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Goals.Gold.Backup.for_GoldGoalsSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid Known = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid Unknown = new("0b0b0b0b-0000-4000-8000-000000000002");
    static readonly Guid AccountWide = new("0b0b0b0b-0000-4000-8000-000000000003");
    static readonly Guid OfUnknown = new("0b0b0b0b-0000-4000-8000-000000000004");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _destination = new(Guid.NewGuid());
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var section = new GoldGoalsSection(Substitute.For<IReadModels>());
        var value = JsonSerializer.SerializeToElement(new[]
        {
            Goal(AccountWide, "Mount fund", null),
            Goal(Guid.NewGuid(), "Bags", Known),
            Goal(OfUnknown, "Flask money", Unknown)
        });
        _restore = section.Restore(value, new BackupRestoreContext
        {
            Workspace = _workspace,
            Character = _ => null,
            RawCharacter = id => id == Known ? _destination : null
        });
    }

    static object Goal(Guid id, string name, Guid? character) => new
    {
        id, name, targetCopper = 1_000_000L, characterId = character, deadline = (string?)null,
        paceWindowDays = 14, dailyMinutes = (int?)null, setAt = "2031-06-01T10:00:00+00:00"
    };

    [Fact] public void should_restore_the_goals_that_have_their_character() => _restore.Events.Count.ShouldEqual(2);
    [Fact] public void should_skip_the_goal_of_an_unmapped_character() => _restore.Skipped.ShouldEqual(1);
    [Fact] public void should_count_the_skip_as_a_missing_character() => _restore.MissingReferenceCode.ShouldEqual(WorkspaceImportWarnings.GoalCharacterNotFound);
    [Fact] public void should_publish_the_skipped_goal_for_the_goals_that_measure_it() => _restore.Published.Keys.Single().ShouldEqual(OfUnknown.ToString("N"));
    [Fact] public void should_keep_the_default_summary_row() => _restore.Summaries.ShouldBeNull();
    [Fact] public void should_record_each_goal_when_it_was_set() => _restore.Events.All(@event => @event.Occurred == DateTimeOffset.Parse("2031-06-01T10:00:00+00:00")).ShouldBeTrue();
}
