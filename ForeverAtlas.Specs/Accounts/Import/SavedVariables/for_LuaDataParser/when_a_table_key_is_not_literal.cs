using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_table_key_is_not_literal : Specification
{
    [Theory]
    [InlineData("x = { [nil] = 1 }")]
    [InlineData("x = { [{}] = 1 }")]
    public void should_reject_with_the_specific_reason(string content) =>
        LuaDataParser.Parse(content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.ExpectedKey);
}
