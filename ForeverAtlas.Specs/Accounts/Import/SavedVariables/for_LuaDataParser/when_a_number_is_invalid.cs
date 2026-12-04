using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_number_is_invalid : Specification
{
    [Theory]
    [InlineData("x = - 1")]
    [InlineData("x = 0x")]
    [InlineData("x = 1e-")]
    [InlineData("x = 1e900")]
    public void should_reject_with_the_specific_reason(string content) =>
        LuaDataParser.Parse(content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.InvalidNumber);
}
