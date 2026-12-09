using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_SyndicatorFile;

public class when_the_layout_is_not_supported : Specification
{
    [Theory]
    [InlineData("SYNDICATOR_CONFIG = { }")]
    [InlineData("SYNDICATOR_DATA = { Version = 3, Characters = { } }")]
    [InlineData("SYNDICATOR_DATA = { Version = 2 }")]
    public void should_refuse_it(string content) => SyndicatorFile.Parse(content).TryGetResult(out _).ShouldBeFalse();
}
