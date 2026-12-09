using ForeverAtlas.Characters.Journey;

namespace ForeverAtlas.Specs.Characters.Journey.for_AutoBiographerFile;

public class when_the_file_is_not_a_character_journal : Specification
{
    bool _parsed;

    void Because() => _parsed = AutoBiographerFile.Parse("AUTOBIOGRAPHER_SETTINGS = { }").TryGetResult(out _);

    [Fact]
    public void should_refuse_it() => _parsed.ShouldBeFalse();
}
