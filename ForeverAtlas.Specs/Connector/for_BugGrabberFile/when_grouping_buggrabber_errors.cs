extern alias connector;

using BugGrabberFile = connector::ForeverAtlas.Connector.BugGrabberFile;
using AddonErrorReport = connector::ForeverAtlas.Settings.Addons.ErrorDigest.AddonErrorReport;
using AddonErrorGroup = connector::ForeverAtlas.Settings.Addons.ErrorDigest.AddonErrorGroup;

namespace ForeverAtlas.Specs.Connector.for_BugGrabberFile;

public class when_grouping_buggrabber_errors : Specification
{
    AddonErrorReport _report = null!;
    AddonErrorGroup _knownAddon = null!;

    void Because()
    {
        const string input = """
            BugGrabberDB = { ["session"] = 9, ["errors"] = {
                { ["message"] = [[Interface\AddOns\Core\file.lua:41: initial error]], ["time"] = 1748700000, ["counter"] = 4 },
                { ["message"] = "latest error", ["stack"] = "Interface/AddOns/Core/file.lua:41\nInterface/AddOns/Other/dependency.lua:6", ["time"] = 1748800000, ["counter"] = 2 },
                { ["message"] = "no add-on frame", ["time"] = 1748900000 },
            } }
            """;
        _report = BugGrabberFile.Summarize(BugGrabberFile.Read(input)!, new Dictionary<string, string?> { ["Core"] = "1.2.3" }, []);
        _knownAddon = _report.Groups.Single(group => group.Addon == "Core");
    }

    [Fact]
    public void should_group_by_the_first_addon_frame_from_the_message_or_stack() =>
        _report.Groups.Select(group => group.Addon).ToArray().ShouldEqual(new string?[] { "Core", null });

    [Fact]
    public void should_sum_occurrences() => _knownAddon.Occurrences.ShouldEqual(6);

    [Fact]
    public void should_use_the_earliest_seen_time() => _knownAddon.FirstSeen.ShouldEqual(DateTimeOffset.FromUnixTimeSeconds(1748700000));

    [Fact]
    public void should_use_the_latest_seen_time() => _knownAddon.LastSeen.ShouldEqual(DateTimeOffset.FromUnixTimeSeconds(1748800000));

    [Fact]
    public void should_sample_the_latest_message() => _knownAddon.SampleMessage.ShouldEqual("latest error");

    [Fact]
    public void should_include_the_installed_version() => _knownAddon.Version.ShouldEqual("1.2.3");
}
