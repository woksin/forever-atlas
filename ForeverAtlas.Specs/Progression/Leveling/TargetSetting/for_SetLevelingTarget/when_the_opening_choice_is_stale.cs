using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_the_opening_choice_is_stale : given.an_active_character
{
    CommandResult _result = null!;

    void Establish()
    {
        Queue([character]);
        scenario.Given.ForEventSource(workspace).Events(new LevelingTargetSet(workspace, new(character, 13, "2031-05-30")));
    }

    async Task Because() => _result = await scenario.Execute(command with { Expected = new TargetCondition(null, null) });

    [Fact] public void should_refuse_the_stale_character_choice() => _result.ValidationResults.ShouldContain(rule => rule.Members.Contains("characterId"));
    [Fact] public Task should_leave_the_existing_target_in_history() => scenario.ShouldNotHaveAppendedEvents();
}
