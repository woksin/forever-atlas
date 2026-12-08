using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetClearing.for_ClearLevelingTarget;

public class when_a_character_retires_before_commit : Specification
{
    readonly CommandScenario<ClearLevelingTarget> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new LevelingTargetSet(_workspace, new(_character, 14, "2031-06-01")));
        _scenario.Given.ForEventSource(_character).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 12, null, "eu", "forever", observedAt, false));
        _scenario.AppendConcurrently(_character, new CharacterArchived(_workspace));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _character));

    [Fact]
    public void should_refuse_the_stale_clear() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_clear() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
