using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Logging;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda;

public class when_recording_activity_for_a_character : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_record_an_instance_entry_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var (scope, character) = Scenario(ownsCharacter);
        var command = new LogInstanceEntry(scope.Id, character, "Test instance", DateTimeOffset.UnixEpoch);

        command.Handle(scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_set_a_timer_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var (scope, character) = Scenario(ownsCharacter);
        var command = new SetCharacterTimer(scope.Id, character, TimerKind.RaidLockout, "Test instance", null, DateTimeOffset.UnixEpoch);

        command.Handle(scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    static (WorkspaceContents Scope, CharacterId Character) Scenario(bool ownsCharacter)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        return (ownsCharacter ? owner : new(WorkspaceId.New(), false, [], []), character);
    }
}
