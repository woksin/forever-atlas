using System.Text.Json;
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
        var document = WorkspaceImportFile.Read(content, _options, out var refusal);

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

        var document = WorkspaceImportFile.Read(backup, _options, out var refusal);

        (document is null && !string.IsNullOrEmpty(refusal)).ShouldBeTrue();
    }

    [Fact]
    public void should_cover_every_section_the_export_writes() => WorkspaceImportFile.UnknownSectionsAmong(
        typeof(ForeverAtlas.Workspaces.Workspace.Exporting.WorkspaceExport).GetProperties().Select(property => property.Name)).ShouldBeEmpty();
}
