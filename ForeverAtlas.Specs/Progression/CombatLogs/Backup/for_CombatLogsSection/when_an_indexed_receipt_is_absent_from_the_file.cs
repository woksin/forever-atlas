using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.CombatLogs.Backup.for_CombatLogsSection;

public class when_an_indexed_receipt_is_absent_from_the_file : Specification
{
    const int Projected = 19;
    readonly WorkspaceId _workspace = WorkspaceId.New();
    WorkspaceMergeReading _preview = null!;

    static string Hash(int index) => index.ToString("x").PadLeft(64, '0');

    static string Log(string hash) =>
        $$"""{"hash":"{{hash}}","startedAt":"2024-01-01T10:00:00Z","endedAt":"2024-01-01T10:05:00Z","partial":false,"raids":[],"deaths":[]}""";

    static JsonElement Logs(IEnumerable<string> hashes) => JsonDocument.Parse($"[{string.Join(',', hashes.Select(Log))}]").RootElement.Clone();

    void Establish()
    {
        var section = new CombatLogsSection(null!);
        var indexedOnly = Hash(100);
        var live = new WorkspaceExport(2, false, []);
        live.FeatureSections.Add(section.Name, Logs(Enumerable.Range(0, Projected).Select(Hash)));
        // One receipt only the index holds, which the file does not mention, and one that is new.
        var incoming = new WorkspaceExport(2, false, []);
        incoming.FeatureSections.Add(section.Name, Logs([Hash(200)]));
        var document = new WorkspaceImportDocument(incoming, [], "fixture-fingerprint") { Translators = [section] };
        var preloads = new Dictionary<string, object?>
        {
            [section.Name] = Enumerable.Range(0, Projected).Select(index => CombatLogId.For(_workspace, Hash(index)).Value)
                .Append(CombatLogId.For(_workspace, indexedOnly).Value).ToArray()
        };
        var merge = new WorkspaceMerge(_workspace, document, live, new WorkspaceContents(_workspace, false, [], []), null, null,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?>(), preloads: preloads);
        _preview = merge.Read(new Dictionary<string, WorkspaceMergeChoice>(), null);
    }

    // 19 projected + 1 indexed only (not in the file) = 20 held, so the one new receipt makes 21 against the cap of 20.
    [Fact]
    public void should_count_the_indexed_receipt_against_the_cap_though_the_file_does_not_name_it() =>
        _preview.Sections.Single(row => row.Section == "combatLogs").OverLimit.ShouldBeTrue();
}
