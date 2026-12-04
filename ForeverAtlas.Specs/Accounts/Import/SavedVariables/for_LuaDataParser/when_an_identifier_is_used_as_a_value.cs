using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_an_identifier_is_used_as_a_value : Specification
{
    readonly string _content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "identifier.lua"));

    [Fact]
    public void should_reject_with_the_specific_reason() =>
        LuaDataParser.Parse(_content, LuaParseLimits.Default).Error!.Reason.ShouldEqual(LuaParseErrorReason.IdentifierValue);
}
