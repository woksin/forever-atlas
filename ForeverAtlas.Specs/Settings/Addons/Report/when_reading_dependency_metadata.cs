using ForeverAtlas.Settings.Addons;
using ForeverAtlas.Settings.Addons.Report;

namespace ForeverAtlas.Specs.Settings.Addons.Report;

public class when_reading_dependency_metadata : Specification
{
    static readonly DateTimeOffset ScannedAt = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    InstalledAddon Describe(int schema, string tocStatus, string[]? required, DateTimeOffset newestFileAt)
    {
        var report = new AddonInventoryReport(schema, ScannedAt, false, 0,
            [new("QuestHelper", null, null, null, tocStatus, [16001], [], [], [], required, ["OptionalPack"], newestFileAt)]);
        return AddonAssessment.Describe(AddonReportSanitizer.Clean(report), 16001).Single();
    }

    [Fact]
    public void should_keep_only_distinct_declared_names_in_the_versioned_report()
    {
        var addon = Describe(2, "read", ["QuestData", "questdata"], ScannedAt.AddDays(-1));
        addon.RequiredDependencies!.ToArray().ShouldEqual(["QuestData"]);
        addon.OptionalDependencies!.ToArray().ShouldEqual(["OptionalPack"]);
        addon.NewestFileAt.ShouldEqual(ScannedAt.AddDays(-1));
    }

    [Theory]
    [InlineData(1, "read", "QuestData")]
    [InlineData(2, "unreadable", "QuestData")]
    [InlineData(2, "read", "WTF/Account/Private")]
    public void should_not_treat_unavailable_or_unsafe_dependency_evidence_as_an_empty_list(int schema, string status, string name) =>
        Describe(schema, status, [name], ScannedAt).RequiredDependencies.ShouldBeNull();

    [Fact]
    public void should_not_publish_a_file_modification_after_the_scan() =>
        Describe(2, "read", [], ScannedAt.AddMinutes(1)).NewestFileAt.ShouldBeNull();
}
