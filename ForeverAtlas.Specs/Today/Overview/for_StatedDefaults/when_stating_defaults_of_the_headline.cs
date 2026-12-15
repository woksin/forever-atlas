using ForeverAtlas.Today.Advice.Current;

namespace ForeverAtlas.Specs.Today.Overview.for_StatedDefaults;

public class when_stating_defaults_of_the_headline : Specification
{
    [Theory]
    [InlineData(false, false, 2)]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(true, true, 0)]
    public void should_state_one_sentence_for_each_default_that_applied(bool hasMarketData, bool preferencesSaved, int expected) =>
        TodayAdvice.StatedDefaultsOf(hasMarketData, preferencesSaved).Count().ShouldEqual(expected);
}
