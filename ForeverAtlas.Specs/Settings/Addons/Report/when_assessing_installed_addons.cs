using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Settings.Addons.Report;

namespace ForeverAtlas.Specs.Settings.Addons.Report;

public class when_assessing_installed_addons : Specification
{
    static readonly DateTimeOffset Written = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
    IReadOnlyList<InstalledAddon> _addons = [];
    IReadOnlyList<string> _recommendations = [];

    void Because()
    {
        var report = new AddonInventoryReport(1, Written, false, 1,
        [
            new("AltsForever", "Alts Forever", "1.16.0", null, "read", [16001], ["AltsForeverDB"], [],
                [new("AltsForeverDB", "account", "Account 1", Written, 2048, 1)]),
            new("Syndicator", "Syndicator", null, null, "read", [11509], ["SYNDICATOR_DATA"], [], []),
            new("MyTool", "My Tool", null, null, "read", [], [], [], [])
        ]);
        _addons = AddonAssessment.Describe(report, 16001);
        _recommendations = AddonAssessment.Recommend(_addons, 16001);
    }

    [Fact] public void should_match_the_configured_interface() => _addons.Select(addon => addon.InterfaceMatch).ToArray()
        .ShouldEqual([InterfaceMatch.Matches, InterfaceMatch.Different, InterfaceMatch.Undeclared]);
    [Fact] public void should_offer_the_alts_forever_import() => _recommendations.Any(text => text.StartsWith("Alts Forever detected: import available")).ShouldBeTrue();
    [Fact] public void should_warn_that_inventory_trackers_overlap() => _recommendations.Any(text => text.Contains("never adds their numbers together")).ShouldBeTrue();
    [Fact] public void should_leave_an_unlisted_addon_without_a_catalog_entry() => _addons.Single(addon => addon.Folder == "MyTool").Known.ShouldBeNull();
}
