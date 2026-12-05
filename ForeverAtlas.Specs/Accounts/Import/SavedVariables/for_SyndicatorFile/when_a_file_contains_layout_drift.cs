using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_SyndicatorFile;

public class when_a_file_contains_layout_drift
{
    [Theory]
    [InlineData("Version = 2", "itemCount = 'private value'")]
    [InlineData("Version = 2", "itemBalance = 5")]
    [InlineData("Version = 37", "itemCount = 5")]
    public void should_refuse_the_whole_file_instead_of_returning_the_valid_rows(string version, string secondItem)
    {
        var content = $$"""
            SYNDICATOR_DATA = {
                {{version}},
                Characters = {
                    ['private name'] = { bags = { [1] = { { itemID = 17, itemCount = 1 }, { itemID = 18, {{secondItem}} } } } }
                }
            }
            """;

        SyndicatorFile.Parse(content).TryGetResult(out _).ShouldBeFalse();
    }
}
