using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_SyndicatorFile;

public class when_reporting_drifted_rows
{
    [Theory]
    [InlineData("itemID = 'a private value'", "itemID", "string")]
    [InlineData("", "itemID", "missing")]
    public void should_expose_only_the_fixed_contract_path_and_types(string field, string suffix, string actual)
    {
        var content = $$"""
            SYNDICATOR_DATA = {
                Version = 2,
                Characters = {
                    ['a private player name'] = { bags = { [23] = { { itemCount = 1, {{field}} } } } }
                }
            }
            """;
        var values = LuaDataParser.Parse(content, LuaParseLimits.Default).Values!;
        var layout = PinnedLayouts.Identify(values)!;

        PinnedLayouts.Check(layout, values).Single().ShouldEqual(
            new LayoutDifference($"SYNDICATOR_DATA.Characters[*].bags[*][*].{suffix}", "integer", actual));
    }
}
