using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.RaidPrep.Assigning;
using ForeverAtlas.Progression.RaidPrep.Templates;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.RaidPrep.Assigning.for_AssignRaidPrep;

public class when_the_linked_raid_plan_is_removed_before_commit : Specification
{
    readonly CommandScenario<AssignRaidPrep> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly RaidPlanId _plan = RaidPlanId.New();
    readonly RaidPrepTemplateId _template = new(Guid.NewGuid());
    CommandResult _result = null!;

    void Establish()
    {
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(_workspace).Events(new RaidPrepTemplateSaved(new(_template, "Prep", [], ["Check gear"])));
        _scenario.Given.ForEventSource(_character).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", observedAt, false));
        _scenario.Given.ForEventSource(_plan).Events(new RaidPlanCreated(
            _workspace, new("raid:example"), "Example raid", observedAt.AddDays(1), null, [_character], new("1.15.0"), "1"));
        _scenario.AppendConcurrently(_plan, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, new(Guid.NewGuid()), _template, _character, _plan, null));

    [Fact]
    public void should_refuse_the_stale_plan_link() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_assignment() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
