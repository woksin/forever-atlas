using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_the_character_is_not_queued : given.an_active_character
{
    CommandResult _result = null!;
    void Establish() => Queue([]);
    async Task Because() => _result = await scenario.Execute(command);

    [Fact] public void should_identify_the_character_as_the_refused_choice() => _result.ValidationResults.ShouldContain(rule => rule.Members.Contains("characterId"));
    [Fact] public Task should_leave_history_unchanged() => scenario.ShouldNotHaveAppendedEvents();
}
