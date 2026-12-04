using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_input_exceeds_the_size_limit : Specification
{
    readonly string _content = new(' ', LuaParseLimits.Default.MaxInputBytes + 1);

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.InputTooLarge);
}
