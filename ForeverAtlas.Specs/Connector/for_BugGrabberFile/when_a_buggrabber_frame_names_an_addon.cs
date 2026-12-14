extern alias connector;

using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_a_buggrabber_frame_names_an_addon : Specification
{
    [Theory]
    [InlineData("Interface/AddOns/DBM-Core/DBM-Core.lua:123: attempt to index a nil value (non-nil)", "DBM-Core", "Interface/AddOns/DBM-Core/", "(non-nil)")]
    [InlineData(@"Interface\AddOns\DBM-StatusBarTimers\main.lua:9: read-only", "DBM-StatusBarTimers", @"Interface\AddOns\DBM-StatusBarTimers\", "read-only")]
    public void should_keep_the_folder_and_lowercase_hyphenated_words(string sample, string folder, string prefix, string detail)
    {
        var group = BugGrabberFile.Summarize([new(DateTimeOffset.UnixEpoch, 1, sample, sample)], new Dictionary<string, string?>(), []).Groups.Single();
        (group.Addon == folder && group.SampleMessage.StartsWith(prefix, StringComparison.Ordinal) &&
            group.SampleMessage.EndsWith(detail, StringComparison.Ordinal) && group.SampleStack == group.SampleMessage).ShouldBeTrue();
    }

    [Theory]
    [InlineData("Interface/AddOns/Quelara-Tools/main.lua:123")]
    [InlineData(@"Interface\AddOns\Quelara-Tools\main.lua:123")]
    public void should_not_disclose_a_known_private_name_in_the_folder(string sample)
    {
        var group = BugGrabberFile.Summarize([new(DateTimeOffset.UnixEpoch, 1, sample, sample)], new Dictionary<string, string?>(), ["Quelara"]).Groups.Single();
        (group.Addon is null && !group.SampleMessage.Contains("Quelara", StringComparison.OrdinalIgnoreCase) &&
            !group.SampleStack!.Contains("Quelara", StringComparison.OrdinalIgnoreCase)).ShouldBeTrue();
    }
}
