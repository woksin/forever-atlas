using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Leveling.Targets.for_LevelingTargetState;

public class when_the_same_target_is_set_again : Specification
{
    readonly ReadModelScenario<LevelingTargetState> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly StoredLevelingTarget _first = new(new(Guid.NewGuid()), 39, "2031-05-30");
    readonly StoredLevelingTarget _second = new(new(Guid.NewGuid()), 52, "2031-06-01");

    async Task Because() => await _scenario.Given.ForEventSource(_workspace).Events(
        new LevelingTargetSet(_workspace, _first),
        new LevelingTargetSet(_workspace, _second),
        new LevelingTargetSet(_workspace, _first));

    [Fact]
    public void should_move_the_repeated_target_to_the_end_of_the_undo_book() => _scenario.Instance!.ToBook()!.Entries
        .ShouldEqual([_second.ToTarget(), _first.ToTarget()]);

    void Destroy() => _scenario.Dispose();
}
