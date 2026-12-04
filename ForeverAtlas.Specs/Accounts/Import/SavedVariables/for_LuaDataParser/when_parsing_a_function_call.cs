using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_parsing_a_function_call : Specification
{
    readonly string _content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "function.lua"));

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.FunctionCall);
}
