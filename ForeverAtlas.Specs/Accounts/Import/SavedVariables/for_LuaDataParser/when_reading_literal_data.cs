using System.Text;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_LuaDataParser;

public class when_reading_literal_data : Specification
{
    const string Content = """
        -- first line comment
        --[=[ second comment ]=]
        literal = {
            ["escaped"] = '\065\x42\n\t\r\z   \"\\\'é',
            [1] = { -0xA, -.25, 3e2, nil, 0; },
            [true] = [==[literal ]=] text]==],
            active = false;
        };
        """;

    LuaParseResult _parsed = null!;
    LuaTable Value => (LuaTable)_parsed.Values!["literal"];
    LuaValue[] Nested => ((LuaTable)Value.Entries[1].Value).Entries.Select(entry => entry.Value).ToArray();

    void Because() => _parsed = LuaDataParser.Parse(Encoding.UTF8.GetBytes(Content), LuaParseLimits.Default);

    [Fact]
    public void should_accept_the_literal_file() => _parsed.Error.ShouldBeNull();

    [Fact]
    public void should_read_string_escapes() => Value.Entries[0].Value.ShouldEqual(new LuaString("AB\n\t\r\"\\'é"));

    [Fact]
    public void should_read_negative_hex() => Nested[0].ShouldEqual(new LuaNumber(-10L));

    [Fact]
    public void should_read_negative_fraction() => Nested[1].ShouldEqual(new LuaNumber(-.25));

    [Fact]
    public void should_keep_integral_exponents_as_integers() => Nested[2].ShouldEqual(new LuaNumber(300L));

    [Fact]
    public void should_preserve_nil() => Nested[3].ShouldEqual(LuaNil.Value);

    [Fact]
    public void should_preserve_zero() => Nested[4].ShouldEqual(new LuaNumber(0L));

    [Fact]
    public void should_read_long_brackets_using_the_matching_delimiter() =>
        Value.Entries[2].ShouldEqual(new KeyValuePair<LuaValue, LuaValue>(new LuaBoolean(true), new LuaString("literal ]=] text")));
}
