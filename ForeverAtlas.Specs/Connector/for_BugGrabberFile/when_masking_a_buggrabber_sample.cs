extern alias connector;

using System.Text.Json;
using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_masking_a_buggrabber_sample : Specification
{
    const string Account = "COPYOFACCOUNT#9";
    const string Character = "Sampleplayer";
    const string SecretLocal = "private-table-data";
    const string MessageTail = "outside-the-message-limit";
    const string StackTail = "outside-the-stack-limit";
    string _payload = null!;
    string _message = null!;
    string _stack = null!;

    void Because()
    {
        var input = $$"""
            BugGrabberDB = {
                ["errors"] = {
                    { ["time"] = 1748700000, ["message"] = [[Interface/AddOns/Example/main.lua:3:
            {{Account.ToLowerInvariant()}}]], ["stack"] = [[Interface/AddOns/Example/main.lua:3:
            {{Character.ToUpperInvariant()}}]], ["locals"] = "{{SecretLocal}}" },
                    { ["time"] = 1748800000, ["message"] = [[Interface/AddOns/Core/main.lua:3:
            C:\Program Files\PrivateGamedir\game.txt
            /Users/Someone/PrivateMacDir/game.txt
            /home/Someone/PrivateLinuxDir/game.txt
            Jori-SpiralRealm
            {{string.Concat(Enumerable.Repeat("message detail ", 40))}}{{MessageTail}}]], ["stack"] = [[Interface/AddOns/Core/main.lua:3:
            D:/PrivateDriveFolder/game.txt
            {{string.Concat(Enumerable.Repeat("stack detail ", 100))}}{{StackTail}}]] },
                },
            }
            """;
        var report = BugGrabberFile.Summarize(BugGrabberFile.Read(input)!, new Dictionary<string, string?>(), [Account, Character]);
        _payload = JsonSerializer.Serialize(report, ConnectorSettings.Json);
        var sample = report.Groups.Single(group => group.Addon == "Core");
        _message = sample.SampleMessage;
        _stack = sample.SampleStack!;
    }

    [Theory]
    [InlineData("PrivateGamedir")]
    [InlineData("PrivateMacDir")]
    [InlineData("PrivateLinuxDir")]
    [InlineData("PrivateDriveFolder")]
    [InlineData("Jori-SpiralRealm")]
    [InlineData(Account)]
    [InlineData(Character)]
    [InlineData(SecretLocal)]
    [InlineData("locals")]
    [InlineData(MessageTail)]
    [InlineData(StackTail)]
    public void should_not_send_private_or_over_limit_text(string text) => _payload.Contains(text, StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    [Fact]
    public void should_keep_the_bounded_addon_relative_message() => (_message.Length == 320 && _message.StartsWith("Interface/AddOns/Core/", StringComparison.Ordinal)).ShouldBeTrue();

    [Fact]
    public void should_keep_the_bounded_addon_relative_stack() => (_stack.Length == 1000 && _stack.StartsWith("Interface/AddOns/Core/", StringComparison.Ordinal)).ShouldBeTrue();
}
