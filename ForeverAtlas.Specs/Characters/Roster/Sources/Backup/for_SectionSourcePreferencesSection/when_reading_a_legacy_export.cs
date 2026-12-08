using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Sources.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Characters.Roster.Sources.Backup.for_SectionSourcePreferencesSection;

public class when_reading_a_legacy_export : Specification
{
    const string Refusal = "A pinned section source is not something Forever Atlas would have exported, so nothing was imported.";
    static readonly Guid Known = Guid.Parse("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unknown = Guid.Parse("0c0c0c0c-0000-4000-8000-000000000002");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();
    SectionSourcePreferencesSection _section = null!;

    void Establish() => _section = new(null!);

    static string Row(Guid id, string section = "0", string source = "addon") => $$"""{"characterId":"{{id}}","section":{{section}},"source":"{{source}}"}""";

    BackupSectionPlan Restore(string json) => _section.Restore(JsonDocument.Parse(json).RootElement,
        new BackupRestoreContext { Workspace = _workspace, Character = _ => null, RawCharacter = id => id == Known ? _owner : null });

    [Fact] public void should_restore_the_known_character() => Restore($"[{Row(Known)},{Row(Unknown)}]").Events.Count.ShouldEqual(1);

    [Fact] public void should_skip_the_unknown_character() => Restore($"[{Row(Known)},{Row(Unknown)}]").Skipped.ShouldEqual(1);

    [Fact] public void should_use_the_legacy_single_summary_row() => Restore($"[{Row(Known)},{Row(Unknown)}]").Summaries.ShouldBeNull();

    [Fact] public void should_report_nothing_when_the_array_is_empty() => Restore("[]").Summaries!.ShouldBeEmpty();

    [Fact] public void should_refuse_the_same_section_pinned_twice() => Restore($"[{Row(Known)},{Row(Known)}]").Refusal.ShouldEqual(Refusal);

    [Fact] public void should_refuse_a_pin_without_a_section() =>
        Restore($$"""[{"characterId":"{{Known}}","source":"addon"}]""").Refusal.ShouldEqual(Refusal);

    [Fact] public void should_refuse_a_section_that_does_not_exist() => Restore($"[{Row(Known, "9")}]").Refusal.ShouldEqual(Refusal);

    [Fact] public void should_refuse_a_pin_that_clears_the_source() => Restore($"[{Row(Known, source: "")}]").Refusal.ShouldEqual(Refusal);
}
