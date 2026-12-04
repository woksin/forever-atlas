using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_string_exceeds_the_byte_limit : Specification
{
    readonly string _content = "x = \"" + new string('é', 32769) + "\"";

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.StringTooLong);
}
