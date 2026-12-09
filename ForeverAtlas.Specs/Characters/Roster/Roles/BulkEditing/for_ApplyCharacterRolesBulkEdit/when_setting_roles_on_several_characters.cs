using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Roster.Roles.BulkEditing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Characters.Roster.Roles.BulkEditing.for_ApplyCharacterRolesBulkEdit;

public class when_setting_roles_on_several_characters : Specification
{
    static async Task<(CommandScenario<ApplyCharacterRolesBulkEdit> Scenario, WorkspaceId Workspace, CharacterId Changed, CharacterId Same, CharacterId Archived)> Given()
    {
        var scenario = new CommandScenario<ApplyCharacterRolesBulkEdit>();
        var workspace = WorkspaceId.New();
        var changed = CharacterId.New();
        var same = CharacterId.New();
        var archived = CharacterId.New();
        var batch = ImportBatchId.For(workspace, "initial");
        CharacterObserved Observed(string name) =>
            new(workspace, batch, "account", name, name, null, null, 60, null, "eu", "forever", DateTimeOffset.UnixEpoch, false);

        scenario.Given.ForEventSource(workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [changed.Value, same.Value, archived.Value]));
        scenario.Given.ForEventSource(changed).Events(Observed("changed"));
        scenario.Given.ForEventSource(same).Events(Observed("same"), new CharacterRolesSet([CharacterRole.Main, CharacterRole.Banker]));
        scenario.Given.ForEventSource(archived).Events(Observed("archived"), new CharacterArchived(workspace));
        return await Task.FromResult((scenario, workspace, changed, same, archived));
    }

    [Fact]
    public async Task should_change_only_the_characters_whose_roles_differ_and_mark_the_bulk_edit()
    {
        var (scenario, workspace, changed, same, _) = await Given();
        await using var disposal = scenario;

        var result = await scenario.Execute(new(workspace, [changed, same], [CharacterRole.Banker, CharacterRole.Main]), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ApplyCharacterRolesBulkEdit, CharacterRolesSet>(changed);
        await scenario.ShouldHaveAppendedEvent<ApplyCharacterRolesBulkEdit, BulkEditRecorded>(workspace);
    }

    [Fact]
    public async Task should_change_no_character_when_one_of_them_is_archived()
    {
        var (scenario, workspace, changed, _, archived) = await Given();
        await using var disposal = scenario;

        var result = await scenario.Execute(new(workspace, [changed, archived], [CharacterRole.Main]), TestContext.Current.CancellationToken);

        result.ShouldNotHaveExceptions();
        Assert.Contains(result.ValidationResults, validation =>
            validation.Reason == ValidationResultReason.Rule && validation.Message == "Character not found in this workspace.");
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_roles_that_are_not_listed_once_each()
    {
        var (scenario, workspace, changed, _, _) = await Given();
        await using var disposal = scenario;

        var result = await scenario.Execute(new(workspace, [changed], [CharacterRole.Main, CharacterRole.Main]), TestContext.Current.CancellationToken);

        result.ShouldNotHaveExceptions();
        Assert.Contains(result.ValidationResults, validation =>
            validation.Reason == ValidationResultReason.Rule && validation.Message == "Choose a valid bulk edit of up to 25 changes.");
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
