using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_total_entries_exceed_the_limit : Specification
{
    readonly string _content = "x = {" + string.Concat(Enumerable.Repeat("{0,0,0,0,0},", 83334)) + "}";

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.TooManyEntries);
}
