using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.Restock.Templates.Saving;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.RaidPrep.Assigning;
using ForeverAtlas.Progression.RaidPrep.Restocking;
using ForeverAtlas.Progression.RaidPrep.Templates;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Progression.RaidPrep.Restocking.for_AddRaidPrepToRestock;

public class when_the_character_gains_a_matching_template_role_before_commit : Specification
{
    readonly CommandScenario<AddRaidPrepToRestock> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly RaidPrepAssignmentId _assignment = new(Guid.NewGuid());
    CommandResult _result = null!;

    void Establish()
    {
        var template = new RaidPrepTemplateId(Guid.NewGuid());
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new RaidPrepTemplateSaved(new(template, "Prep", [new(1, "Potion", 2, null, null)], [])),
            new RaidPrepAssigned(new(_assignment, template, "Prep", _character, null, null, [new(1, "Potion", 2)], [], [])),
            new RestockTemplateSaved(new(Guid.NewGuid()), "Main", null, CharacterRole.Main, [new(1, 2, null)]));
        _scenario.Given.ForEventSource(_character).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", observedAt, false));
        _scenario.AppendConcurrently(_character, new CharacterRolesSet([CharacterRole.Main]));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _assignment));

    [Fact]
    public void should_refuse_the_stale_restock_decision() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_a_personal_target() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
