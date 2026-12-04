using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_input_is_not_utf8 : Specification
{
    [Fact]
    public void should_reject_invalid_input_bytes() =>
        LuaDataParser.Parse(new byte[] { 0xFF }, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.InvalidEncoding);

    [Fact]
    public void should_reject_invalid_input_surrogates() =>
        LuaDataParser.Parse("x = '\ud800'", LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.InvalidEncoding);
}
