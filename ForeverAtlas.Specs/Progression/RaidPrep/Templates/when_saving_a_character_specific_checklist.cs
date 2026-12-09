using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.RaidPrep.Templates;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression.RaidPrep.Templates;

public class when_saving_a_character_specific_checklist : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_save_only_in_the_assigned_characters_workspace(bool ownsCharacter)
    {
        var character = CharacterId.New();
        var owner = new WorkspaceContents(WorkspaceId.New(), false, [character.Value], []);
        var scope = ownsCharacter ? owner : new WorkspaceContents(WorkspaceId.New(), false, [], []);
        var command = new SaveRaidPrepTemplate(scope.Id, new(Guid.NewGuid()), new RaidPrepTemplateName("Prep"), [new(1, "Potion", 2, character, null)], []);

        command.Handle(scope).TryGetResult(out _).ShouldEqual(ownsCharacter);
    }
}
