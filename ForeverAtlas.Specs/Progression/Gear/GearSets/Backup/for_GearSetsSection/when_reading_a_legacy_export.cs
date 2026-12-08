using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GearSets.Backup;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Gear.GearSets.Backup.for_GearSetsSection;

public class when_reading_a_legacy_export : Specification
{
    const string Set = """{"name":"Raid","source":0,"observedAt":null,"importedAt":"2024-01-01T00:00:00Z","slots":[{"slot":1,"itemId":5}]}""";
    const string OtherAddon = """{"name":"Town","source":1,"observedAt":null,"importedAt":"2024-01-02T00:00:00Z","slots":[{"slot":2,"itemId":6}]}""";
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();
    GearSetsSection _section = null!;

    void Establish() => _section = new(null!);

    static string Owner(string key, params string[] sets) => $$"""{"characterKey":"{{key}}","characterName":"Name","sets":[{{string.Join(',', sets)}}]}""";

    BackupSectionPlan Restore(string json) => _section.Restore(JsonDocument.Parse(json).RootElement, new BackupRestoreContext
    {
        Json = BackupJson.Options,
        Workspace = _workspace,
        Character = _ => null,
        CharactersByKey = key => key == "known" ? [_owner] : []
    });

    [Fact] public void should_record_one_observation_per_addon() =>
        Restore($"[{Owner("known", Set, OtherAddon)}]").Events.Count.ShouldEqual(2);

    [Fact] public void should_count_sets_and_not_events_in_the_summary_row() =>
        Restore($"[{Owner("known", Set, OtherAddon)}]").Summaries!.Single().ShouldEqual(new BackupSectionSummary("gearSets", 2, 0));

    [Fact] public void should_skip_sets_of_an_unknown_character_with_one_warning_per_owner_row()
    {
        var plan = Restore($"[{Owner("known", Set)},{Owner("unknown", Set, OtherAddon)}]");
        plan.Summaries!.Single().ShouldEqual(new BackupSectionSummary("gearSets", 1, 2));
        plan.Warnings[WorkspaceImportWarnings.GearSetsCharacterNotFound].ShouldEqual(1);
    }

    [Fact] public void should_report_no_row_for_an_empty_array() => Restore("[]").Summaries!.ShouldBeEmpty();

    [Fact] public void should_refuse_an_owner_without_sets() =>
        Restore($"[{Owner("known")}]").Refusal.ShouldEqual("The gear sets section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_offer_one_merge_row_per_character_and_addon() =>
        _section.Preview(JsonDocument.Parse($"[{Owner("known", Set, OtherAddon)}]").RootElement, BackupJson.PreviewSide).Length.ShouldEqual(2);

    [Fact] public void should_merge_the_taken_rows_back_into_one_owner_row() =>
        _section.Merge(_section.Preview(JsonDocument.Parse($"[{Owner("known", Set, OtherAddon)}]").RootElement, BackupJson.PreviewSide))
            .EnumerateArray().Single().GetProperty("sets").GetArrayLength().ShouldEqual(2);
}
