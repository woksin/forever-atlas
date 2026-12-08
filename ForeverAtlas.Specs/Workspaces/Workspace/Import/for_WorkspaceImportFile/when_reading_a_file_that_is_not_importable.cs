using System.Runtime.CompilerServices;
using System.Text.Json;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportFile;

public class when_reading_a_file_that_is_not_importable
{
    static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"accountExports":[]}""")]
    [InlineData("""{"schemaVersion":3,"isDemo":false,"accountExports":[]}""")]
    [InlineData("""{"schemaVersion":2,"isDemo":true,"accountExports":[]}""")]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":{}}""")]
    [InlineData("""{"schemaVersion":2,"SchemaVersion":2,"isDemo":false,"accountExports":[]}""")]
    [InlineData("""{"schemaVersion":2,"isDemo":false,"accountExports":[],"dropTargets":"all of them"}""")]
    public void should_refuse_it_and_say_why(string content)
    {
        var document = WorkspaceImportFile.Read(content, _options, out var refusal, BackupOwnerCatalog.Owners());

        (document is null && !string.IsNullOrEmpty(refusal)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("sections")]
    [InlineData("string size")]
    public void should_refuse_oversized_content_including_unknown_sections(string limit)
    {
        var values = new Dictionary<string, object?> { ["schemaVersion"] = 2, ["accountExports"] = Array.Empty<object>() };
        if (limit == "sections")
        {
            for (var index = 0; index < 129; index++) values.Add($"future{index}", null);
        }
        else values.Add("future", new string('x', (64 * 1024) + 1));
        var backup = JsonSerializer.Serialize(values, _options);

        var document = WorkspaceImportFile.Read(backup, _options, out var refusal, BackupOwnerCatalog.Owners());

        (document is null && !string.IsNullOrEmpty(refusal)).ShouldBeTrue();
    }

    [Fact]
    public void should_cover_every_envelope_name_the_export_writes() => WorkspaceImportFile.UnknownSectionsAmong(
        typeof(WorkspaceExport).GetProperties().Select(property => property.Name).Where(name => name != nameof(WorkspaceExport.FeatureSections))).ShouldBeEmpty();

    // The export writes one feature section per discovered section, so each is handled by exactly one owner: never also by the central list.
    [Fact]
    public void should_have_one_owner_for_every_feature_section_the_export_writes()
    {
        var names = typeof(IWorkspaceBackupSection).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IWorkspaceBackupSection).IsAssignableFrom(type))
            .Select(type => ((IWorkspaceBackupSection)RuntimeHelpers.GetUninitializedObject(type)).Name).ToArray();

        names.Concat(WorkspaceImportFile.HandledSections).GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ShouldBeEmpty();
    }
}
