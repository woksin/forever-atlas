extern alias connector;

using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;
using AddonErrorReport = connector::ForeverAtlas.Settings.Addons.ErrorDigest.AddonErrorReport;
using ErrorCaptureState = connector::ForeverAtlas.Settings.Addons.ErrorDigest.ErrorCaptureState;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_the_buggrabber_store_has_many_entries_and_large_locals : Specification
{
    AddonErrorReport _report = null!;
    int _totalEntries;

    void Because()
    {
        _totalEntries = 1000;
        var entries = Enumerable.Range(0, _totalEntries - 1).Select(time => $"{{ time = {time}, message = 'error' }}");
        var largeLocals = new string('x', 90_000);
        var latest = $"{{ time = {_totalEntries - 1}, message = 'latest error', locals = \"{largeLocals}\" }}";
        var input = $"BugGrabberDB = {{ errors = {{ {string.Join(',', entries.Append(latest))} }} }}";
        _report = BugGrabberFile.Read(input) is { } parsed
            ? BugGrabberFile.Summarize(parsed, new Dictionary<string, string?>(), [])
            : new(ErrorCaptureState.Unavailable, false, []);
    }

    [Fact]
    public void should_report_the_store_as_truncated_instead_of_unavailable() =>
        (_report.State == ErrorCaptureState.Recorded && _report.Truncated).ShouldBeTrue();

    [Fact]
    public void should_count_only_the_newest_errors() => _report.Groups.Single().Occurrences.ShouldEqual(AddonErrorReport.MaximumErrors);

    [Fact]
    public void should_include_the_latest_error_even_with_large_locals() => _report.Groups.Single().SampleMessage.ShouldEqual("latest error");
}
