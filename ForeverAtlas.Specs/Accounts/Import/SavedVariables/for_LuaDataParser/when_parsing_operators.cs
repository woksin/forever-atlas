using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_parsing_operators : Specification
{
    [Theory]
    [InlineData("x = #{}")]
    [InlineData("x = 1+1")]
    [InlineData("x = ~0")]
    [InlineData("x = 3*2")]
    public void should_reject_with_the_specific_reason(string content) =>
        LuaDataParser.Parse(content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.UnsupportedOperator);
}
