using System.Text.Json;
using ForeverAtlas.Diagnostics.Crashes.Capture;

namespace ForeverAtlas.Specs.Diagnostics.Crashes.Capture.for_CrashReportRedactor;

public class when_capturing_an_exception : Specification
{
    [Theory]
    [InlineData("/home/PrivateHome/saved.lua", "PrivateHome")]
    [InlineData(@"D:\NonstandardInstall\_classic_\WTF\Account\PrivateFolder\SavedVariables", "NonstandardInstall")]
    [InlineData(@"WTF\Account\PrivateFolder\SavedVariables", "PrivateFolder")]
    [InlineData("UnseenCharacter on UnseenRealm", "UnseenCharacter")]
    [InlineData("UnseenCharacter on UnseenRealm", "UnseenRealm")]
    [InlineData("workspace 3f2504e0-4f89-41d3-9a0c-0305e82c3301", "3f2504e0")]
    [InlineData("player@example.test", "player@example.test")]
    [InlineData("api_key=fixture-key; Authorization: Bearer fixture-token", "fixture-key")]
    [InlineData("api_key=fixture-key; Authorization: Bearer fixture-token", "fixture-token")]
    [InlineData("https://example.test/?page=PrivateQuery", "PrivateQuery")]
    [InlineData("Cookie: foreveratlas.device.1=FixtureDeviceCredential", "FixtureDeviceCredential")]
    [InlineData("X-Atlas-Local-Session: FixtureSessionSecret", "FixtureSessionSecret")]
    [InlineData("pairing code: 123456", "123456")]
    [InlineData("Private seller and an unlabelled note", "Private seller and an unlabelled note")]
    public void should_keep_private_input_out_of_the_report(string input, string privateValue)
    {
        var error = new InvalidOperationException(input, new Exception(input)) { Source = input, HelpLink = input };
        error.Data[input] = input;
        var payload = CrashReportRedactor.Server(error, DateTimeOffset.UnixEpoch);
        JsonSerializer.Serialize(payload).Contains(privateValue, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
    }

    [Fact]
    public void should_keep_a_diagnostic_category() =>
        CrashReportRedactor.Server(new IOException("private detail"), DateTimeOffset.UnixEpoch).Category.ShouldEqual("IOException");
}
