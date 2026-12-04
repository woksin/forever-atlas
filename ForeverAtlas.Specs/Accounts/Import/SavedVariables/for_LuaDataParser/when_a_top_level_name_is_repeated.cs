using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_a_top_level_name_is_repeated : Specification
{
    readonly string _content = "x = true; x = false";

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.DuplicateAssignment);
}
