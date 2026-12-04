using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_string_is_unterminated : Specification
{
    [Theory]
    [InlineData("x = 'unclosed")]
    [InlineData("x = [==[unclosed]=]")]
    public void should_reject_with_the_specific_reason(string content) =>
        LuaDataParser.Parse(content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.UnterminatedString);
}
