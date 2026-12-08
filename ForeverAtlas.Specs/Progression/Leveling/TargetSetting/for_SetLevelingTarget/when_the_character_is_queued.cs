using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;

namespace ForeverAtlas.Specs.Progression.Leveling.TargetSetting.for_SetLevelingTarget;

public class when_the_character_is_queued : given.an_active_character
{
    CommandResult _result = null!;

    void Establish()
    {
        Queue([character]);
        scenario.Given.ForEventSource(workspace).Events(
            new LevelingTargetSet(workspace, new(character, 13, "2031-05-30")),
            new LevelingTargetCleared(workspace, character));
    }

    async Task Because() => _result = await scenario.Execute(command with { Expected = new TargetCondition(null, null) });

    [Fact] public void should_accept_the_target() => _result.ShouldBeSuccessful();
    [Fact] public Task should_record_the_requested_deadline_for_the_character_in_the_workspace_history() => scenario.ShouldHaveAppendedEvent<SetLevelingTarget, LevelingTargetSet>(
        workspace, fact => fact.WorkspaceId == workspace && fact.Target.CharacterId == character &&
            fact.Target.Level == 14 && fact.Target.Date == "2031-06-01");
}
