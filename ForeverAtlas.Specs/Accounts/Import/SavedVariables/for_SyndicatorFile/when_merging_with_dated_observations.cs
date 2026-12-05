using ForeverAtlas.Accounts.Import;
using static ForeverAtlas.Accounts.Import.SectionCompleteness;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_SyndicatorFile;

/// <summary>
/// The dedup rule for an undated partial Syndicator section against the other inventory sources.
/// </summary>
public class when_merging_with_dated_observations : Specification
{
    static readonly DateTimeOffset _seen = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public void should_fill_a_container_nothing_is_known_about() => SectionMerge.ShouldReplace(null, null, Partial, null).ShouldBeTrue();

    [Theory]
    [InlineData(Partial)]
    [InlineData(Complete)]
    public void should_not_replace_a_dated_observation(SectionCompleteness current) =>
        SectionMerge.ShouldReplace(current, _seen, Partial, null).ShouldBeFalse();

    [Theory]
    [InlineData(Partial)]
    [InlineData(Complete)]
    public void should_be_replaced_by_a_dated_observation(SectionCompleteness incoming) =>
        SectionMerge.ShouldReplace(Partial, null, incoming, _seen).ShouldBeTrue();
}
