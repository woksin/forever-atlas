using ForeverAtlas.Accounts.Import;
using static ForeverAtlas.Accounts.Import.SectionCompleteness;

namespace ForeverAtlas.Specs.Accounts.Import.for_SectionProvenanceMerge;

public class when_combining_observations : Specification
{
    static readonly DateTimeOffset _seen = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Theory]
    [InlineData("syndicator", "syndicator", true)]
    [InlineData("syndicator", "alts-forever", false)]
    [InlineData(null, "syndicator", false)]
    [InlineData("syndicator", null, false)]
    [InlineData(null, null, false)]
    public void should_refresh_an_undated_observation_only_from_the_same_known_source(string? current, string? incoming, bool expected) =>
        SectionProvenanceMerge.ShouldReplace(Partial, null, current, Partial, null, incoming).ShouldEqual(expected);

    [Fact]
    public void should_not_replace_a_dated_observation_with_an_undated_one_from_the_same_source() =>
        SectionProvenanceMerge.ShouldReplace(Partial, _seen, "syndicator", Partial, null, "syndicator").ShouldBeFalse();

    [Fact]
    public void should_replace_an_undated_observation_with_a_dated_one_from_another_source() =>
        SectionProvenanceMerge.ShouldReplace(Partial, null, "syndicator", Partial, _seen, "forever-atlas-addon").ShouldBeTrue();
}
