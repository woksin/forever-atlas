using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression.Raids.Planning;

public class when_creating_a_plan_for_a_character : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_create_the_plan_only_in_the_characters_workspace(bool ownsCharacter)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        var scope = ownsCharacter ? owner : new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var command = new CreateRaidPlan(scope.Id, new("test-raid"), DateTimeOffset.UnixEpoch, [character], null);

        command.Provide(scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }
}
