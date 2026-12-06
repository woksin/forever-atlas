using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Progression.Leveling.TargetSetting;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_the_character_is_queued : given.an_active_character
{
    CommandResult _result = null!;
    void Establish() => Queue([character]);
    async Task Because() => _result = await scenario.Execute(command);

    [Fact] public void should_accept_the_target() => _result.ShouldBeSuccessful();
    [Fact] public Task should_record_the_requested_deadline_on_the_character() => scenario.ShouldHaveAppendedEvent<SetLevelingTarget, LevelingTargetSet>(
        character, fact => fact.WorkspaceId == workspace && fact.Level == command.Level && fact.Date == command.Date);
}
