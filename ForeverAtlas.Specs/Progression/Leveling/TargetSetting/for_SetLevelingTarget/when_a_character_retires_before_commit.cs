using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_a_character_retires_before_commit : given.an_active_character
{
    CommandResult _result = null!;

    void Establish()
    {
        Queue([character]);
        scenario.Given.ForEventSource(workspace).Events(new LevelingTargetSet(workspace, new(character, 13, "2031-05-30")));
        command = command with { Expected = new TargetCondition(new(13), new(new DateOnly(2031, 5, 30))) };
        scenario.AppendConcurrently(character, new CharacterArchived(workspace));
    }

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_refuse_the_stale_set() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_new_target() => scenario.ShouldNotHaveAppendedEvents();
}
