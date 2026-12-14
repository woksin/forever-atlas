extern alias connector;

using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;
using ErrorCaptureState = connector::ForeverAtlas.Settings.Addons.ErrorDigest.ErrorCaptureState;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_the_buggrabber_error_store_is_empty_or_unrecognized : Specification
{
    [Fact]
    public void should_report_an_initialized_empty_store_as_recorded()
    {
        var report = BugGrabberFile.Summarize(BugGrabberFile.Read("BugGrabberDB = { errors = {} }")!, new Dictionary<string, string?>(), []);
        (report.State == ErrorCaptureState.Recorded && report.Groups.Length == 0).ShouldBeTrue();
    }

    [Theory]
    [InlineData("BugGrabberDB = {}")]
    [InlineData("BugSackDB = { errors = {} }")]
    [InlineData("BugGrabberDB = { errors = { { time = 1748700000, message = 'error', counter = -1 } } }")]
    public void should_not_treat_unrecognized_data_as_an_empty_store(string input) => BugGrabberFile.Read(input).ShouldBeNull();
}
