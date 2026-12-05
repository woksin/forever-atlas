extern alias connector;

using LocalFiles = connector::ForeverAtlas.Connector.LocalFiles;

namespace ForeverAtlas.Specs.Connector.for_LocalFiles;

public class when_a_local_file_exceeds_the_byte_limit : Specification
{
    DirectoryInfo _directory = null!;
    string _input = null!;
    Exception? _error;

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _directory = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        _input = Path.Combine(_directory.FullName, "snapshot.lua");
        File.WriteAllBytes(_input, [1, 2]);
    }

    async Task Because() => _error = await Catch.Exception(() => LocalFiles.Read(_input, 1, default));

    [Fact]
    public void should_reject_the_read() => _error.ShouldBeOfExactType<InvalidDataException>();

    void Destroy() => _directory.Delete(recursive: true);
}
