using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Characters.Roster.Roles.for_SetCharacterRoles;

public class when_the_workspace_retires : Specification
{
    public enum Retirement { Active, BeforeCommand, BeforeCommit }

    [Theory]
    [InlineData(Retirement.Active)]
    [InlineData(Retirement.BeforeCommand)]
    [InlineData(Retirement.BeforeCommit)]
    public async Task should_not_append_character_roles_in_a_retired_workspace(Retirement retirement)
    {
        await using var scenario = new CommandScenario<SetCharacterRoles>();
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture workspace"), false));
        scenario.Given.ForEventSource(character).Events(new CharacterObserved(workspace, ImportBatchId.New(), "fixture", "mage", "Fixture Mage",
            "Mage", "Human", 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));
        if (retirement == Retirement.BeforeCommand) scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        if (retirement == Retirement.BeforeCommit) scenario.AppendConcurrently(workspace, new WorkspaceDeleted());

        var result = await scenario.Execute(new(workspace, character, [CharacterRole.Main]));

        if (retirement == Retirement.Active)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<SetCharacterRoles, CharacterRolesSet>(character);
        }
        else
        {
            result.ShouldNotHaveExceptions();
            Assert.Contains(result.ValidationResults, validation => retirement == Retirement.BeforeCommit
                ? validation.Reason == ValidationResultReason.ConcurrencyViolation && validation.ReasonDetail == "ReadChanged"
                : validation.Reason == ValidationResultReason.Rule);
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
