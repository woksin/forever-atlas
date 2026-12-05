using ForeverAtlas.Characters.Journey;

namespace ForeverAtlas.Specs.Characters.Journey.for_AutoBiographerFile;

public class when_parsing_the_fixture : Specification
{
    AutoBiographerFile _file = null!;

    void Because() => AutoBiographerFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "AutoBiographer.v1.lua")))
        .TryGetResult(out _file!).ShouldBeTrue();

    [Fact]
    public void should_read_every_supported_event() => _file.Moments.Count.ShouldEqual(11);

    [Fact]
    public void should_keep_repeated_identical_events_apart() => _file.Moments.Select(moment => moment.Key).Distinct().Count().ShouldEqual(11);

    [Fact]
    public void should_name_only_creature_killers() =>
        string.Join("|", _file.Moments.Where(moment => moment.Kind == JourneyMomentKind.Died).Select(moment => moment.Subject ?? "-"))
            .ShouldEqual("Synthetic Boar|-|-|-");

    [Fact]
    public void should_not_carry_other_player_names() =>
        _file.Moments.Any(moment => moment.Subject?.Contains("Rival", StringComparison.Ordinal) == true).ShouldBeFalse();

    [Fact]
    public void should_count_skipped_events_by_reason() =>
        string.Join("|", _file.Skipped.Select(skipped => $"{skipped.Label}={skipped.Count}")).ShouldEqual("FirstKill=1|Malformed event=1|SpellLearned=1");

    [Fact]
    public void should_not_expose_the_stored_character_guid() => _file.SourceId!.Contains("SYNTHETIC", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
}
