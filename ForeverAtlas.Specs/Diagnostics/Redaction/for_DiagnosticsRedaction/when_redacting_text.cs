using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Specs.Diagnostics.Redaction.for_DiagnosticsRedaction;

public class when_redacting_text : Specification
{
    static readonly string[] _names = ["Thraxxia", "Mainframe", "AlabasterReef", "PrivateSeller"];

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
    [InlineData("Bearer a1", "a1")]
    [InlineData("api-key: fixture-with-space additional data", "additional data")]
    [InlineData("Cookie: unrelated=first; foreveratlas.device.1=fixture-device", "fixture-device")]
    [InlineData("Set-Cookie: private=short-cookie; Secure", "short-cookie")]
    [InlineData("Proxy-Authorization: Basic aHVuZ2Vy", "aHVuZ2Vy")]
    [InlineData("X-Atlas-Local-Session: short-custom-header", "short-custom-header")]
    [InlineData("X-Anything-Private: custom-auth-value", "custom-auth-value")]
    [InlineData("pairing code: 123456", "123456")]
    [InlineData("device credential: a short password", "a short password")]
    [InlineData("device credentials=[fixture]", "fixture")]
    [InlineData("session_secret=secret-seed", "secret-seed")]
    [InlineData("foreveratlas.lanSession.1=opaque-value", "opaque-value")]
    [InlineData("GET /feed?mystery=private-query", "private-query")]
    [InlineData("notes: a private conversation", "a private conversation")]
    [InlineData("player=EntirelyNewPlayer", "EntirelyNewPlayer")]
    [InlineData("Realm Name: Unknown Realm", "Unknown Realm")]
    [InlineData("CharacterName=Private Name", "Private Name")]
    [InlineData("observed on AlabasterReef", "AlabasterReef")]
    [InlineData("sold by PrivateSeller", "PrivateSeller")]
    [InlineData("password=hunter2 token: s3cr3tvalue", "hunter2")]
    [InlineData("key sk-ant-abcdefghijklmnopqrstuvwx", "abcdefghijklmnopqrstuvwx")]
    [InlineData("workspace 3f2504e0-4f89-41d3-9a0c-0305e82c3301 failed", "3f2504e0")]
    [InlineData("import for thraxxia on MAINFRAME failed", "thraxxia")]
    public void should_remove_the_sensitive_value(string text, string secret) =>
        DiagnosticsRedaction.RedactText(text, _names).Contains(secret, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    [Theory]
    [InlineData("client_secret", "7")]
    [InlineData("OPENAI_API_KEY", "'a!'")]
    [InlineData("authToken", "x")]
    [InlineData("service-private-key", "a b")]
    [InlineData("service_TOKEN_backup", "k")]
    [InlineData("customApiKeyValue", "d")]
    [InlineData("sessionCookie", "3")]
    public void should_redact_the_whole_value_of_compound_sensitive_keys(string key, string value) =>
        DiagnosticsRedaction.RedactText($"{key}={value}", []).ShouldEqual($"{key}={DiagnosticsRedaction.Redacted}");

    [Theory]
    [InlineData("/Users/jane/PrivateCharacter/file.lua")]
    [InlineData("/home/Jane Doe/config")]
    [InlineData("file:///home/jane/PrivateCharacter/file.lua")]
    [InlineData(@"C:\Users\Jane Doe\AppData\PrivateCharacter.db")]
    [InlineData(@"D:\Documents and Settings\Jane Doe\private.txt")]
    [InlineData(@"\\host\Users\Jane Doe\private.txt")]
    public void should_replace_the_absolute_home_path_with_a_tilde(string homePath) =>
        DiagnosticsRedaction.RedactText($"opened {homePath}", []).ShouldEqual("opened ~");

    [Fact] void should_mask_oversized_free_text() =>
        DiagnosticsRedaction.RedactText(new string('x', 10_000), _names).ShouldEqual(DiagnosticsRedaction.Redacted);

    [Theory]
    [InlineData("accountAlias")]
    [InlineData("authorization")]
    [InlineData("Proxy_Authorization")]
    [InlineData("set-cookie")]
    [InlineData("X-Local-Auth")]
    [InlineData("characterName")]
    [InlineData("realmName")]
    [InlineData("playerName")]
    [InlineData("pairingCode")]
    [InlineData("deviceCredentials")]
    [InlineData("sessionSecret")]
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
