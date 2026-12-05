using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Specs.Diagnostics.Redaction.for_DiagnosticsRedaction;

public class when_redacting_text : Specification
{
    static readonly string[] _names = ["Thraxxia", "Mainframe"];

    [Theory]
    [InlineData("failed at https://example.test/feed?apikey=abc123&realm=x#top", "abc123")]
    [InlineData("https://user:hunter2@example.test/feed", "hunter2")]
    [InlineData("https://example.test?contact=kori@example.test", "kori")]
    [InlineData("feed/next?cursor=opaque&contact=kori@example.test", "opaque")]
    [InlineData("read WTF/Account/Atlas Two/Realm/Mage/file.lua", "Atlas Two")]
    [InlineData(@"read C:\WoW\WTF\Account\Atlas Two\SavedVariables\Atlas.lua", "Atlas Two")]
    [InlineData("read /home/Jane Doe/.config/Atlas", "Jane Doe")]
    [InlineData("Data Source=atlas.db;User ID=Jill;Application Name=Jill's Atlas", "Jill's Atlas")]
    [InlineData("Password=s3cr3t;Application Name=Jill's Atlas", "Jill's Atlas")]
    [InlineData("https://example.test/characters/Thr%61xxia", "Thr%61xxia")]
    [InlineData("opened /Users/jane/Library/ForeverAtlas/db", "jane")]
    [InlineData("opened /home/jane/.local/share/ForeverAtlas", "jane")]
    [InlineData("opened C:\\Users\\jane\\AppData\\Local\\ForeverAtlas", "jane")]
    [InlineData("Authorization: Bearer abcdefghijklmnop1234", "abcdefghijklmnop1234")]
    [InlineData("password=hunter2 token: s3cr3tvalue", "hunter2")]
    [InlineData("key sk-ant-abcdefghijklmnopqrstuvwx", "abcdefghijklmnopqrstuvwx")]
    [InlineData("workspace 3f2504e0-4f89-41d3-9a0c-0305e82c3301 failed", "3f2504e0")]
    [InlineData("import for thraxxia on MAINFRAME failed", "thraxxia")]
    public void should_remove_the_sensitive_value(string text, string secret) =>
        DiagnosticsRedaction.RedactText(text, _names).Contains(secret, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    [Fact] void should_mask_oversized_free_text() =>
        DiagnosticsRedaction.RedactText(new string('x', 10_000), _names).ShouldEqual(DiagnosticsRedaction.Redacted);

    [Theory]
    [InlineData("accountAlias")]
    [InlineData("notes")]
    [InlineData("apiKey")]
    [InlineData("name")]
    public void should_redact_values_of_sensitive_properties(string property)
    {
        var document = new System.Text.Json.Nodes.JsonObject { [property] = "plain value", ["count"] = 3 };
        var redacted = (System.Text.Json.Nodes.JsonObject)DiagnosticsRedaction.Redact(document, [])!;
        redacted[property]!.GetValue<string>().ShouldEqual(DiagnosticsRedaction.Redacted);
        redacted["count"]!.GetValue<int>().ShouldEqual(3);
    }
}
