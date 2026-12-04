using ForeverAtlas.Accounts.Import;
using static ForeverAtlas.Accounts.Import.SectionCompleteness;

namespace ForeverAtlas.Specs.Accounts.Import.for_SectionMerge;

public class when_combining_observations : Specification
{
    static readonly DateTimeOffset _newer = new(2025, 12, 4, 13, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(Complete, -1)]
    [InlineData(Partial, -1)]
    [InlineData(Complete, 0)]
    [InlineData(Partial, 0)]
    [InlineData(Unknown, 1)]
    public void should_keep_current_complete_section(SectionCompleteness incoming, int offset) =>
        SectionMerge.ShouldReplace(Complete, _newer, incoming, _newer.AddHours(offset)).ShouldBeFalse();

    [Theory]
    [InlineData(null, Unknown, 0)]
    [InlineData(Unknown, Complete, -1)]
    [InlineData(Partial, Complete, 0)]
    [InlineData(Complete, Partial, 1)]
    public void should_accept_new_information(SectionCompleteness? current, SectionCompleteness incoming, int offset) =>
        SectionMerge.ShouldReplace(current, _newer, incoming, _newer.AddHours(offset)).ShouldBeTrue();
}
