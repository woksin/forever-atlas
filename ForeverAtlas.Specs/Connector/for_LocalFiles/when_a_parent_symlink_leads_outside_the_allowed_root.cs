extern alias connector;

using LocalFiles = connector::ForeverAtlas.Connector.LocalFiles;

namespace ForeverAtlas.Specs.Connector.for_LocalFiles;

public class when_a_parent_symlink_leads_outside_the_allowed_root : Specification
{
    DirectoryInfo _directory = null!;
    string _input = null!;
    Exception? _error;

    public static bool IsWindows => OperatingSystem.IsWindows();

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _directory = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        var outside = _directory.CreateSubdirectory("outside");
        var allowed = _directory.CreateSubdirectory("allowed");
        File.WriteAllBytes(Path.Combine(outside.FullName, "snapshot.lua"), [1]);
        var link = Path.Combine(allowed.FullName, "redirect");
        Directory.CreateSymbolicLink(link, outside.FullName);
        _input = Path.Combine(link, "snapshot.lua");
    }

    async Task Because() => _error = await Catch.Exception(() => LocalFiles.Read(_input, 16, default));

    [Fact(Skip = "Creating symlinks on Windows requires Developer Mode or elevated privileges.", SkipWhen = nameof(IsWindows))]
    public void should_reject_the_read() => _error.ShouldBeOfExactType<InvalidDataException>();

    void Destroy() => _directory.Delete(recursive: true);
}
