using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_string_escape_is_invalid : Specification
{
    [Theory]
    [InlineData("x = '\\j'")]
    [InlineData("x = '\\256'")]
    [InlineData("x = '\\x0G'")]
    public void should_reject_with_the_specific_reason(string content) =>
        LuaDataParser.Parse(content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.InvalidEscape);
}
