extern alias connector;

using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_a_buggrabber_sample_contains_a_private_identifier : Specification
{
    [Theory]
    [InlineData(@"\\fileserver\share\PrivateNetworkDir.lua", "PrivateNetworkDir")]
    [InlineData(@"\uSeRs\Someone\PrivateRootedDir.lua", "PrivateRootedDir")]
    [InlineData(",/vOlUmEs/External/PrivateDir/file.lua", "PrivateDir")]
    [InlineData("</Volumes/External/PrivateDir/file.lua", "PrivateDir")]
    [InlineData("|/Volumes/External/PrivateDir/file.lua", "PrivateDir")]
    [InlineData("{/Volumes/External/PrivateDir/file.lua", "PrivateDir")]
    [InlineData(@"'e:\Private Quoted Drive\file.lua'", "Private Quoted Drive")]
    [InlineData("Thrall-Draenor", "Thrall-Draenor")]
    [InlineData("Naïve-артас", "Naïve-артас")]
    [InlineData("薩爾-德拉諾", "薩爾-德拉諾")]
    [InlineData("pLaYeR-123-a1B2c3d4", "pLaYeR-123-a1B2c3d4")]
    [InlineData("SampleTag#1234", "SampleTag#1234")]
    public void should_mask_the_identifier_in_the_outgoing_sample(string original, string privateText)
    {
        var sample = $"Interface/AddOns/Core/main.lua:3: {original}";
        var report = BugGrabberFile.Summarize([new(DateTimeOffset.UnixEpoch, 1, sample, sample)], new Dictionary<string, string?>(), []);
        var group = report.Groups.Single();
        (group.SampleMessage.Contains(privateText, StringComparison.OrdinalIgnoreCase) ||
            group.SampleStack!.Contains(privateText, StringComparison.OrdinalIgnoreCase)).ShouldBeFalse();
    }
}
