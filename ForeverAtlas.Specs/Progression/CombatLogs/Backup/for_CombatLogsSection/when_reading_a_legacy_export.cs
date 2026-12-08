using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.CombatLogs.Backup.for_CombatLogsSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly string Hash = new('a', 64);
    static readonly Guid Fighter = Guid.NewGuid();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();
    CombatLogsSection _section = null!;

    void Establish() => _section = new(null!);

    static string Log(string hash) => $$"""
        {"hash":"{{hash}}","startedAt":"2024-01-01T10:00:00Z","endedAt":"2024-01-01T10:05:00Z","partial":false,"raids":[],
         "deaths":[{"characterId":"{{Fighter}}","at":"2024-01-01T10:00:00Z","zone":null},{"characterId":"{{Fighter}}","at":"2024-01-01T10:05:00Z","zone":null}]}
        """.Replace("\n", string.Empty);

    BackupSectionPlan Restore(string json, bool entered, object? preload = null) => _section.Restore(JsonDocument.Parse(json).RootElement, new BackupRestoreContext
    {
        Json = BackupJson.Options,
        Workspace = _workspace,
        Character = _ => null,
        Entered = id => entered && id == Fighter ? _owner : null,
        Preload = preload
    });

    [Fact] public void should_report_receipts_and_not_events_in_the_summary_row() =>
        Restore($"[{Log(Hash)}]", true).Summaries!.Single().ShouldEqual(new BackupSectionSummary("combatLogs", 1, 0));

    [Fact] public void should_skip_a_receipt_the_workspace_already_indexed() =>
        Restore($"[{Log(Hash)}]", true, new[] { CombatLogId.For(_workspace, Hash).Value }).Summaries!.Single().ShouldEqual(new BackupSectionSummary("combatLogs", 0, 1));

    [Fact] public void should_skip_a_receipt_whose_characters_are_unavailable_and_warn_once()
    {
        var plan = Restore($"[{Log(Hash)}]", false);
        plan.Summaries!.Single().ShouldEqual(new BackupSectionSummary("combatLogs", 0, 1));
        plan.Warnings[WorkspaceImportWarnings.CombatLogCharacterUnavailable].ShouldEqual(1);
    }

    [Fact] public void should_refuse_the_same_receipt_twice() =>
        Restore($"[{Log(Hash)},{Log(Hash)}]", true).Refusal.ShouldEqual("A combat log entry is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_report_no_row_for_an_empty_array() => Restore("[]", true).Summaries!.ShouldBeEmpty();
}
