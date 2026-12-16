extern alias connector;

using Source = connector::ForeverAtlas.Connector.AddonLoadoutSource;

namespace ForeverAtlas.Specs.Connector.for_AddonLoadout;

public class when_the_character_mapping_escapes_the_install : Specification
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact]
    public void should_reject_traversal() =>
        Assert.Throws<InvalidDataException>(() => new Source("WTF/Account/../../outside/AddOns.txt", Guid.NewGuid()).Resolve(Path.GetTempPath()));

    [Fact(Skip = "Creating symlinks on Windows requires Developer Mode or elevated privileges.", SkipWhen = nameof(IsWindows))]
    public void should_reject_a_linked_account()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        var directory = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        try
        {
            var install = directory.CreateSubdirectory("client");
            var accounts = install.CreateSubdirectory("WTF/Account");
            var outside = directory.CreateSubdirectory("outside");
            Directory.CreateSymbolicLink(Path.Combine(accounts.FullName, "linked"), outside.FullName);

            Assert.Throws<InvalidDataException>(() => new Source("WTF/Account/linked/realm/name/AddOns.txt", Guid.NewGuid()).Resolve(install.FullName));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
