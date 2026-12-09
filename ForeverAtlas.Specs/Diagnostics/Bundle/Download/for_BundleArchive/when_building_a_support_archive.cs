using System.IO.Compression;
using ForeverAtlas.Diagnostics.Bundle.Download;

namespace ForeverAtlas.Specs.Diagnostics.Bundle.Download.for_BundleArchive;

public class when_building_a_support_archive : Specification
{
    Dictionary<string, string> _sections;
    string[] _entries;
    string[] _preview;

    void Establish() => _sections = new(StringComparer.OrdinalIgnoreCase)
    {
        ["app.json"] = "{}",
        ["crash-reports.json"] = "[]",
        ["settings.json"] = "private settings",
        ["player-data.db"] = "private data",
        ["logs/recent-logs.txt"] = "raw logs",
        ["../config.json"] = "raw config",
        ["CONFIG.JSON"] = "different file"
    };

    async Task Because()
    {
        var (payload, files) = await BundleArchive.Create(_sections, CancellationToken.None);
        using var zip = new ZipArchive(new MemoryStream(payload));
        _entries = zip.Entries.Select(entry => entry.FullName).ToArray();
        _preview = files;
    }

    [Fact] void should_only_include_allowlisted_files() => _entries.ShouldContainOnly("app.json", "crash-reports.json");

    [Fact] void should_list_only_the_files_in_the_archive_in_the_preview() => _preview.ShouldContainOnly(_entries);
}
