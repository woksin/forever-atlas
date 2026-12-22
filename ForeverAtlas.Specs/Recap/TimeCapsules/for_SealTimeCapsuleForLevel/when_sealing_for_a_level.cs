using ForeverAtlas.Recap.TimeCapsules.Sealing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Recap.TimeCapsules.for_SealTimeCapsuleForLevel;

public class when_sealing_for_a_level
{
    readonly CapsuleWorkspace _workspace = new();

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void should_refuse_an_unsupported_level(int level)
    {
        var result = Command(level).Handle(_workspace.Contents, null, _workspace.Character(), null);

        Assert.Equal("invalidLevel", result.AsT1.ReasonDetail);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_refuse_a_level_already_observed(bool inPlayedTime)
    {
        var result = Command(60).Handle(_workspace.Contents, null, _workspace.Character(inPlayedTime ? 59 : 60),
            inPlayedTime ? _workspace.Played(60, CapsuleWorkspace.Now) : null);

        Assert.Equal("reachedLevel", result.AsT1.ReasonDetail);
    }

    [Fact]
    public void should_refuse_a_foreign_character()
    {
        var result = Command(60).Handle(_workspace.Contents, null, _workspace.Character() with { WorkspaceId = WorkspaceId.New() }, null);

        Assert.Equal("missingCharacter", result.AsT1.ReasonDetail);
    }

    [Fact]
    public void should_seal_for_only_the_chosen_character_and_level_even_without_an_observed_level()
    {
        var capsule = Command(60).Handle(_workspace.Contents, null, _workspace.Character(), null).AsT0.Capsule;

        Assert.Null(capsule.OpensOn);
        Assert.Equal(_workspace.CharacterId, capsule.LevelTarget?.CharacterId);
        Assert.Equal(60, capsule.LevelTarget?.Level);
    }

    SealTimeCapsuleForLevel Command(int level) => new(_workspace.Id, new("A note"), _workspace.CharacterId, new(level));
}
