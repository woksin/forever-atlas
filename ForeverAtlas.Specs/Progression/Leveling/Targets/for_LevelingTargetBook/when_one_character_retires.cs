using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Leveling.Targets.for_LevelingTargetBook;

public class when_one_character_retires : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _remaining = new(Guid.NewGuid());
    readonly ReadModelScenario<LevelingTargetBook> _scenario = new();
    LevelingTargetBook? _book;

    void Establish()
    {
        var retiring = new CharacterId(Guid.NewGuid());
        var target = new LevelingTargetSet(_workspace, new(21), new(new DateOnly(2031, 6, 1)));
        _scenario.Given.ForEventSource(_remaining).Events(target);
        _scenario.Given.ForEventSource(retiring).Events(target, new CharacterArchived(_workspace));
    }
    void Because() => _book = _scenario.InstanceForEventSourceId(_workspace);
    void Destroy() => _scenario.Dispose();

    [Fact] public void should_keep_only_the_other_characters_target() => _book!.Entries.Single().CharacterId.ShouldEqual(_remaining);
}
