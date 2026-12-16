extern alias connector;

using System.Runtime.InteropServices;
using System.Text.Json;
using CacheStatus = connector::ForeverAtlas.Settings.MacroLibrary.MacroCacheStatus;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using Scan = connector::ForeverAtlas.Connector.MacroLibraryScan;

namespace ForeverAtlas.Specs.Connector.for_MacroLibraryScan;

public class when_reading_mapped_caches : Specification
{
    const string Account = "WTF/Account/LocalAccountFixture";
    const string Character = Account + "/Realm/Character";
    const string Valid = "MACRO 1 \"Travel\" INV_Misc_QuestionMark\r\n#showtooltip\r\n/cast Hearthstone\u0007\r\nEND\r\n\r\nMACRO 2 \"Empty\" 134400\r\nEND\r\n";

    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact]
    public async Task should_send_only_mapped_macros_and_opaque_source_ids()
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new Client();
        await File.WriteAllTextAsync(client.AccountCache, Valid, token);
        File.SetLastWriteTimeUtc(client.AccountCache, new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        await File.WriteAllTextAsync(client.CharacterCache, "MACRO 7 \"Hello\" inv_icon\n/say Hello\nEND\n", token);
        await File.WriteAllTextAsync(client.Root.CreateSubdirectory("WTF/Account/Unmapped").FullName + "/macros-cache.txt", "UNMAPPED_CANARY", token);
        foreach (var file in new[] { "config-cache.wtf", "bindings-cache.wtf", "SavedVariables/AddOn.lua" })
            await File.WriteAllTextAsync(Path.Combine(client.Root.FullName, Account, file), "PRIVATE_FILE_CANARY", token);

        var report = await Scan.Read(client.Settings, token);
        var account = report.Readings.Single(reading => reading.Source.IsAccount);
        account.Source.Id.ShouldEqual(client.AccountId);
        account.Version.Status.ShouldEqual(CacheStatus.Readable);
        account.Version.ModifiedAt.ShouldEqual(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero));
        account.Version.ContentHash.ShouldEqual("f75e9fc242678954ca2cda34ff7d2c96109ae9bc25b8e197d1aef08b598f1a54");
        account.Version.Macros.Select(macro => (macro.Id, macro.Name, macro.Icon, macro.Body)).ShouldEqual([
            (1, "Travel", "INV_Misc_QuestionMark", "#showtooltip\n/cast Hearthstone"), (2, "Empty", "134400", "")]);
        var character = report.Readings.Single(reading => !reading.Source.IsAccount);
        character.Source.Id.ShouldEqual(client.CharacterId);
        character.Version.Macros.Single().Name.ShouldEqual("Hello");
        var wire = JsonSerializer.Serialize(report);
        new[] { client.Root.FullName, "LocalAccountFixture", "Realm", "PRIVATE_FILE_CANARY", "UNMAPPED_CANARY" }
            .Any(value => wire.Contains(value, StringComparison.Ordinal)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("missing-end", true)]
    [InlineData("unknown-format", true)]
    [InlineData("line-limit", true)]
    [InlineData("macro-limit", true)]
    [InlineData("byte-limit", false)]
    public async Task should_report_bad_files_as_unreadable_without_partial_entries(string failure, bool hasHash)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new Client();
        var content = failure switch
        {
            "missing-end" => Valid + "MACRO 3 \"Incomplete\" 1\n/say hi",
            "unknown-format" => "SET ignored 1",
            "line-limit" => Valid + new string('\n', 1024),
            "macro-limit" => string.Concat(Enumerable.Range(1, 129).Select(id => $"MACRO {id} \"Macro\" 1\nEND\n")),
            _ => Valid + new string(' ', Scan.MaximumFileBytes),
        };
        await File.WriteAllTextAsync(client.AccountCache, content, token);
        await File.WriteAllTextAsync(client.CharacterCache, string.Empty, token);

        var report = await Scan.Read(client.Settings, token);

        var unavailable = report.Readings.Single(reading => reading.Source.IsAccount).Version;
        unavailable.Status.ShouldEqual(CacheStatus.Unreadable);
        unavailable.Macros.ShouldBeEmpty();
        (unavailable.ContentHash is not null && unavailable.ModifiedAt is not null).ShouldEqual(hasHash);
        report.Readings.Single(reading => !reading.Source.IsAccount).Version.Status.ShouldEqual(CacheStatus.Readable);
    }

    [Theory]
    [InlineData("WTF/Account/../Other")]
    [InlineData("WTF/Account/LocalAccountFixture/config-cache.wtf")]
    [InlineData("WTF/Account/LocalAccountFixture/SavedVariables")]
    public async Task should_refuse_account_mappings_other_than_account_directories(string path)
    {
        using var client = new Client();
        var settings = client.Settings with { MacroAccountSources = [new(path, client.AccountId)] };

        var refusal = await Catch.Exception(() => Scan.Read(settings, TestContext.Current.CancellationToken));

        refusal.ShouldBeOfExactType<InvalidDataException>();
    }

    [Theory(Skip = "The Unix link fixture is not supported on Windows.", SkipWhen = nameof(IsWindows))]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_not_read_another_account_file_through_a_link(bool symbolic)
    {
        using var client = new Client();
        var token = TestContext.Current.CancellationToken;
        var other = Path.Combine(client.Root.FullName, Account, "config-cache.wtf");
        await File.WriteAllTextAsync(other, Valid, token);
        if (symbolic) File.CreateSymbolicLink(client.AccountCache, other);
        else Link(other, client.AccountCache).ShouldEqual(0);

        var reading = (await Scan.Read(client.Settings, token)).Readings.Single(reading => reading.Source.IsAccount).Version;

        reading.Status.ShouldEqual(CacheStatus.Unreadable);
        reading.ContentHash.ShouldBeNull();
    }

    [DllImport("libc", EntryPoint = "link")]
    static extern int Link([MarshalAs(UnmanagedType.LPUTF8Str)] string target, [MarshalAs(UnmanagedType.LPUTF8Str)] string link);

    sealed class Client : IDisposable
    {
        public Client() { Root.CreateSubdirectory(Character); Root.CreateSubdirectory(Account + "/SavedVariables"); }

        public DirectoryInfo Root { get; } = Directory.CreateDirectory(Path.Combine(
            OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath(), $"forever-atlas-spec-{Guid.NewGuid():N}"));
        public Guid AccountId { get; } = Guid.NewGuid();
        public Guid CharacterId { get; } = Guid.NewGuid();
        public string AccountCache => Path.Combine(Root.FullName, Account, "macros-cache.txt");
        public string CharacterCache => Path.Combine(Root.FullName, Character, "macros-cache.txt");
        public ConnectorSettings Settings => new()
        {
            WowRoots = [Root.FullName], AddonsInstall = new(0, ""),
            MacroAccountSources = [new(Account, AccountId)], MacroCharacterSources = [new(Character, CharacterId)],
        };

        public void Dispose() => Root.Delete(recursive: true);
    }
}
