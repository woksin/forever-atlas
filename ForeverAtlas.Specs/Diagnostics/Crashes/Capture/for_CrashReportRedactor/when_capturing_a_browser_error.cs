using System.Text.Json;
using ForeverAtlas.Diagnostics.Crashes;
using ForeverAtlas.Diagnostics.Crashes.Capture;

namespace ForeverAtlas.Specs.Diagnostics.Crashes.Capture.for_CrashReportRedactor;

public class when_capturing_a_browser_error : Specification
{
    [Theory]
    [InlineData("react", "TypeError", "TypeError")]
    [InlineData("window-error", "ReferenceError", "ReferenceError")]
    [InlineData("unhandled-rejection", "https://example.test/?contact=player@example.test", "Error")]
    [InlineData("react", "UnseenCharacter-UnseenRealm", "Error")]
    [InlineData("window-error", @"C:\UnseenInstall\WTF\Account\PrivateFolder", "Error")]
    public void should_export_only_a_standard_error_category(string source, string rawCategory, string expected) =>
        JsonSerializer.Serialize(CrashReportRedactor.Browser(source, rawCategory, DateTimeOffset.UnixEpoch))
            .ShouldEqual(JsonSerializer.Serialize(new CrashReportPayload(DateTimeOffset.UnixEpoch, source, expected, [])));

    [Fact]
    public void should_reject_an_arbitrary_source_instead_of_exporting_it() =>
        CrashReportRedactor.Browser("UnseenCharacter-UnseenRealm", "TypeError", DateTimeOffset.UnixEpoch).ShouldBeNull();
}
