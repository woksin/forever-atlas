using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.Leveling.Backup.for_LevelingPreferencesSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid Known = Guid.Parse("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unknown = Guid.Parse("0c0c0c0c-0000-4000-8000-000000000002");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();
    LevelingPreferencesSection _section = null!;

    void Establish() => _section = new(null!);

    static string Row(Guid id, int horizon = 7) => $$"""{"characterId":"{{id}}","style":0,"avoidPvp":false,"solo":true,"horizon":{{horizon}}}""";

    BackupSectionPlan Restore(string json) => _section.Restore(JsonDocument.Parse(json).RootElement,
        new BackupRestoreContext { Workspace = _workspace, Character = _ => null, RawCharacter = id => id == Known ? _owner : null });

    [Fact] public void should_restore_the_known_character() => Restore($"[{Row(Known)},{Row(Unknown)}]").Events.Count.ShouldEqual(1);

    [Fact] public void should_skip_the_unknown_character() => Restore($"[{Row(Known)},{Row(Unknown)}]").Skipped.ShouldEqual(1);

    [Fact] public void should_use_the_legacy_single_summary_row() => Restore($"[{Row(Known)},{Row(Unknown)}]").Summaries.ShouldBeNull();

    [Fact] public void should_report_nothing_when_the_array_is_empty() => Restore("[]").Summaries!.ShouldBeEmpty();

    [Fact] public void should_refuse_a_character_listed_twice() =>
        Restore($"[{Row(Known)},{Row(Known)}]").Refusal.ShouldEqual("A leveling preference is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_refuse_a_horizon_the_screen_cannot_set() =>
        Restore($"[{Row(Known, 11)}]").Refusal.ShouldEqual("A leveling preference is not something Forever Atlas would have exported, so nothing was imported.");
}
