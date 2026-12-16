extern alias connector;

using System.Runtime.InteropServices;
using System.Text.Json;
using Scan = connector::ForeverAtlas.Connector.CharacterSettingScan;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using Source = connector::ForeverAtlas.Connector.CharacterSettingSource;

namespace ForeverAtlas.Specs.Connector.for_CharacterSettingScan;

public class when_reading_character_caches : Specification
{
    const string RelativeCharacter = "WTF/Account/AccountFolderFixture/Realm/Character";
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact]
    public async Task should_send_only_allow_listed_entries_and_count_all_other_lines()
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new Client();
        await File.WriteAllTextAsync(client.ConfigPath, """
            SET cameraDistanceMaxZoomFactor "2.60"
            SET showTimestamps "%H:%M "
            SET useUiScale "1"
            SET uiScale "PasswordCanary"
            SET accountName "AccountCanary"
            SET password "PasswordCanary"
            SET token "TokenCanary"
            SET portal "PortalCanary"
            SET unsupported "UnlistedCanary"
            SET chatStyle im
            SET
            """, token);
        await File.WriteAllTextAsync(client.BindingsPath, """
            bind SHIFT-F1 ACTIONBUTTON1
            bind CTRL-= ACTIONBUTTON2
            bind F2 SPELL PasswordCanary
            bind F3 TokenCanary/path
            bind ACCOUNT_NAME ACTIONBUTTON3
            bind F4 ACTIONBUTTON4
            bind F4 ACTIONBUTTON5
            SET accountName "AccountCanary"
            bind
            """, token);
        await File.WriteAllTextAsync(Path.Combine(client.Root.FullName, "WTF/Config.wtf"), "SET chatStyle \"classic\"", token);
        await File.WriteAllTextAsync(Path.Combine(client.Root.FullName, "WTF/Account/AccountFolderFixture/config-cache.wtf"), "SET nameplateMotion \"1\"", token);

        var report = await Scan.Read(client.Settings, token);

        var reading = report.Characters.Single();
        reading.CharacterId.ShouldEqual(client.CharacterId);
        reading.Settings!.Entries.Select(entry => (entry.Name, entry.Value)).ToArray().ShouldEqual([
            ("cameraDistanceMaxZoomFactor", "2.6"), ("showTimestamps", "%H:%M"), ("useUiScale", "1")]);
        reading.Settings.SkippedLines.ShouldEqual(8);
        reading.Bindings!.Entries.Select(entry => (entry.Name, entry.Value)).ToArray().ShouldEqual([
            ("CTRL-=", "ACTIONBUTTON2"), ("SHIFT-F1", "ACTIONBUTTON1")]);
        reading.Bindings.SkippedLines.ShouldEqual(7);
        JsonSerializer.Serialize(report).Contains("Canary", StringComparison.Ordinal).ShouldBeFalse();
        JsonSerializer.Serialize(report).Contains("AccountFolderFixture", StringComparison.Ordinal).ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_not_send_a_partial_cache_above_the_byte_or_line_limit(bool byteLimit)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new Client();
        var padding = byteLimit ? new string(' ', Scan.MaximumFileBytes) : new string('\n', 1024);
        await File.WriteAllTextAsync(client.ConfigPath, "SET useUiScale \"1\"\n" + padding, token);
        await File.WriteAllTextAsync(client.BindingsPath, "bind A ACTIONBUTTON1", token);

        var reading = (await Scan.Read(client.Settings, token)).Characters.Single();

        reading.Settings.ShouldBeNull();
        reading.Bindings!.Entries.Single().Value.ShouldEqual("ACTIONBUTTON1");
    }

    [Theory]
    [InlineData("WTF/Config.wtf")]
    [InlineData("WTF/Account/AccountFolderFixture")]
    [InlineData("WTF/Account/../../Other")]
    public void should_refuse_mappings_outside_the_character_directory(string path) =>
        Catch.Exception(() => new Source(path, Guid.NewGuid()).Resolve(Path.GetTempPath())).ShouldBeOfExactType<InvalidDataException>();

    [Theory(Skip = "The Unix link fixture is not supported on Windows.", SkipWhen = nameof(IsWindows))]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_not_read_a_cache_linking_to_an_account_file(bool symbolic)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new Client();
        var target = Path.Combine(client.Root.FullName, "WTF/Config.wtf");
        await File.WriteAllTextAsync(target, "SET useUiScale \"1\"", token);
        if (symbolic) File.CreateSymbolicLink(client.ConfigPath, target);
        else Link(target, client.ConfigPath).ShouldEqual(0);

        var report = await Scan.Read(client.Settings, token);

        report.Characters.Single().Settings.ShouldBeNull();
    }

    [DllImport("libc", EntryPoint = "link")]
    static extern int Link([MarshalAs(UnmanagedType.LPUTF8Str)] string target, [MarshalAs(UnmanagedType.LPUTF8Str)] string link);

    sealed class Client : IDisposable
    {
        public Client() => Root.CreateSubdirectory(RelativeCharacter);

        public DirectoryInfo Root { get; } = Directory.CreateDirectory(Path.Combine(
            OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), $"forever-atlas-spec-{Guid.NewGuid():N}"));
        public Guid CharacterId { get; } = Guid.NewGuid();
        public string BindingsPath => Path.Combine(CharacterPath, "bindings-cache.wtf");
        public string ConfigPath => Path.Combine(CharacterPath, "config-cache.wtf");
        public ConnectorSettings Settings => new() { WowRoots = [Root.FullName], AddonsInstall = new(0, ""), CharacterSettingSources = [new(RelativeCharacter, CharacterId)] };

        string CharacterPath => Path.Combine(Root.FullName, RelativeCharacter);

        public void Dispose() => Root.Delete(recursive: true);
    }
}
