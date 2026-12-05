using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Sampling;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.Sessions;

public class when_assigning_a_farm_session_to_a_character : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_start_a_session_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var (scope, character) = Scenario(ownsCharacter);
        var command = new StartFarmSession(scope.Id, character, null);

        command.Provide(scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_log_a_session_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var (scope, character) = Scenario(ownsCharacter);
        var start = DateTimeOffset.UnixEpoch;
        var command = new LogFarmSession(scope.Id, new(character, null, start, start.AddMinutes(5), 0, null, [], [], null));

        command.Handle(null, scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_load_sample_sessions_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var (scope, character) = Scenario(ownsCharacter);
        var command = new LoadSampleFarmSessions(scope.Id, character);

        command.Handle(null, TimeProvider.System, scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }

    static (WorkspaceContents Scope, CharacterId Character) Scenario(bool ownsCharacter)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        return (ownsCharacter ? owner : new(WorkspaceId.New(), false, [], []), character);
    }
}
