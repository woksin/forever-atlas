extern alias connector;

using Scan = connector::ForeverAtlas.Connector.ScreenshotListingScan;
using ConnectorConfig = connector::ForeverAtlas.Connector.ConnectorSettings;

namespace ForeverAtlas.Specs.Connector.for_ScreenshotListingScan;

public class when_listing_the_approved_client : Specification
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact]
    public void should_keep_the_newest_image_names_and_count_other_entries()
    {
        using var client = new ScreenshotClient();
        var directory = client.Install.CreateSubdirectory("Screenshots");
        var older = new DateTime(2025, 2, 3, 12, 0, 0, DateTimeKind.Utc);
        for (var index = 0; index < 2000; index++)
            Touch(directory, $"atlas-{index:D4}.jpg", older);
        Touch(directory, "newest.TGA", older.AddMinutes(1));
        Touch(directory, "notes.txt", older.AddMinutes(2));
        Touch(client.Install, "outside.png", older.AddMinutes(3));
        directory.CreateSubdirectory("nested.jpeg");

        var report = Scan.Read(client.Settings, TestContext.Current.CancellationToken);

        report.Files.Length.ShouldEqual(2000);
        report.Files[0].Name.ShouldEqual("newest.TGA");
        report.Files[0].ModifiedAt.ShouldEqual(new DateTimeOffset(older.AddMinutes(1)));
        report.Files[^1].Name.ShouldEqual("atlas-1998.jpg");
        report.Skipped.ShouldEqual(3);
    }

    [Fact(Skip = "Creating symlinks on Windows requires Developer Mode or elevated privileges.", SkipWhen = nameof(IsWindows))]
    public void should_refuse_a_linked_screenshot_folder()
    {
        using var client = new ScreenshotClient();
        Directory.CreateSymbolicLink(Path.Combine(client.Install.FullName, "Screenshots"), client.Root.CreateSubdirectory("outside").FullName);

        var error = Catch.Exception(() => Scan.Read(client.Settings, TestContext.Current.CancellationToken));

        error.ShouldBeOfExactType<InvalidDataException>();
    }

    [Fact(Skip = "Creating symlinks on Windows requires Developer Mode or elevated privileges.", SkipWhen = nameof(IsWindows))]
    public void should_count_an_image_symlink_without_reporting_it()
    {
        using var client = new ScreenshotClient();
        var directory = client.Install.CreateSubdirectory("Screenshots");
        var outside = Touch(client.Root, "outside.png", new DateTime(2025, 2, 3, 12, 0, 0, DateTimeKind.Utc));
        File.CreateSymbolicLink(Path.Combine(directory.FullName, "linked.png"), outside);

        var report = Scan.Read(client.Settings, TestContext.Current.CancellationToken);

        report.Files.ShouldBeEmpty();
        report.Skipped.ShouldEqual(1);
    }

    static string Touch(DirectoryInfo directory, string name, DateTime modifiedAt)
    {
        var path = Path.Combine(directory.FullName, name);
        File.WriteAllBytes(path, []);
        File.SetLastWriteTimeUtc(path, modifiedAt);
        return path;
    }

    sealed class ScreenshotClient : IDisposable
    {
        internal DirectoryInfo Root { get; } = Directory.CreateDirectory(Path.Combine(
            OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), $"forever-atlas-spec-{Guid.NewGuid():N}"));

        internal DirectoryInfo Install => Root.CreateSubdirectory("client");
        internal ConnectorConfig Settings => new() { WowRoots = [Root.FullName], AddonsInstall = new(0, "client") };

        public void Dispose() => Root.Delete(recursive: true);
    }
}
