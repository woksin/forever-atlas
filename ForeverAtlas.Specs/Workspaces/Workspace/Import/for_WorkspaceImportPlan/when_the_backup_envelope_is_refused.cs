using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

/// <summary>The refusal of a file is the first failure of the legacy phases: caps, then raw shape, then deserialization, then typed validity.</summary>
public class when_the_backup_envelope_is_refused : given.an_exported_workspace
{
    const string Unreadable = "The file could not be read as a Forever Atlas workspace export.";
    const string BadTargets = """[{"characterId":"not-a-guid","level":40,"date":"2031-05-31"}]""";

    public static TheoryData<string, string> Failures => new()
    {
        { """{"schemaVersion":3,"isDemo":false,"accountExports":[]}""", "The file uses export schema 3. This version of Forever Atlas reads up to schema 2; update before importing it." },
        { Envelope("""{"capped":[1,2]}"""), "The section capped holds more than can be imported, so nothing was imported." },
        { Envelope("""{"nested":[{"rows":[1,2]}]}"""), "The section nested.rows holds more than can be imported, so nothing was imported." },
        { Envelope("""{"capped":[1,2],"levelingTargets":"x"}"""), "The section capped holds more than can be imported, so nothing was imported." },
        { Envelope("""{"levelingTargets":""" + BadTargets + "}"), Unreadable }
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void should_report_the_first_failure_of_the_legacy_phases(string content, string expected)
    {
        var sections = new IWorkspaceBackupSection[]
        {
            new LevelingTargetsSection(Substitute.For<Cratis.Chronicle.ReadModels.IReadModels>()),
            new given.a_recording_backup_section("capped", [new(["capped"], 1, int.MaxValue)]),
            new given.a_recording_backup_section("nested", [new(["nested", "*", "rows"], 1, int.MaxValue)])
        };

        WorkspaceImportFile.Read(content, Options, out var refusal, BackupOwnerCatalog.With(sections)).ShouldBeNull();

        refusal.ShouldEqual(expected);
    }

    [Fact]
    public void should_refuse_a_leveling_section_over_its_limit_with_the_generic_text()
    {
        var rows = string.Join(',', Enumerable.Repeat("null", new LevelingTargetsSection(Substitute.For<Cratis.Chronicle.ReadModels.IReadModels>()).MaximumEntries + 1));

        WorkspaceImportFile.Read(Envelope($$"""{"levelingTargets":[{{rows}}]}"""), Options, out var refusal,
            BackupOwnerCatalog.Owners());

        refusal.ShouldEqual(Unreadable);
    }

    // The envelope's own properties first, the section properties of the case after them.
    static string Envelope(string sections) => """{"schemaVersion":2,"isDemo":false,"accountExports":[],""" + sections.TrimStart('{');
}
