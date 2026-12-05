using ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.AdapterDrift.for_AdapterDriftReport;

public class when_listing_recent_drift
{
    static readonly DateTimeOffset _refusedAt = DateTimeOffset.FromUnixTimeSeconds(1770000000);
    static readonly LayoutDifference[] _fields = [new("SYNDICATOR_DATA.Version", "supportedVersion", "unsupportedVersion")];

    [Theory]
    [InlineData(-1, true)]
    [InlineData(1, false)]
    public void should_keep_the_last_good_time_and_only_clear_drift_after_a_good_import(int acceptedDays, bool visible)
    {
        var acceptedAt = _refusedAt.AddDays(acceptedDays);
        var report = new AdapterDriftReport(new WorkspaceId(Guid.NewGuid()),
            [new("syndicator", _fields, _refusedAt, acceptedAt)]);

        var findings = AdapterDriftReport.Findings(report, []);
        findings.Length.ShouldEqual(visible ? 1 : 0);
        if (visible) findings.Single().LastGoodImport.ShouldEqual((DateTimeOffset?)acceptedAt);
    }
}
