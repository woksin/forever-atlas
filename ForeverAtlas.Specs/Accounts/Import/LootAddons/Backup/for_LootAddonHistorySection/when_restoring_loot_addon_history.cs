using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons.Backup;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Accounts.Import.LootAddons.Backup.for_LootAddonHistorySection;

public class when_restoring_loot_addon_history : Specification
{
    static readonly Guid SourceCharacter = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid OtherCharacter = new("0b0b0b0b-0000-4000-8000-000000000002");
    static readonly string Entry = $$"""{"recordId":"{{new string('A', 64)}}","source":"gargul","itemId":19019,"date":"2031-06-01","isSoftReserve":false}""";
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _destination = new(Guid.NewGuid());
    LootAddonHistorySection _section = null!;
    BackupSectionPlan _restored = null!;
    BackupSectionPlan _unresolved = null!;
    BackupSectionPlan _merged = null!;
    BackupSectionPlan _twoSourcesOneOwner = null!;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var one = JsonDocument.Parse($$"""[{"characterId":"{{SourceCharacter:D}}","entries":[{{Entry}}]}]""").RootElement;
        var two = JsonDocument.Parse($$"""[{"characterId":"{{SourceCharacter:D}}","entries":[{{Entry}}]},{"characterId":"{{OtherCharacter:D}}","entries":[{{Entry}}]}]""").RootElement;
        var resolver = BackupRestoreContext.FromResolver(_workspace, id => id == SourceCharacter ? _destination : null);
        _restored = _section.Restore(one, resolver);
        _unresolved = _section.Restore(two, resolver);
        _merged = _section.Restore(one, new() { Workspace = _workspace, IsMerge = true, Character = id => _destination });
        _twoSourcesOneOwner = _section.Restore(two, BackupRestoreContext.FromResolver(_workspace, _ => _destination));
    }

    [Fact]
    public void should_record_the_evidence_on_the_destination_character_stream()
    {
        var recorded = _restored.Events.Single();
        (recorded.EventSourceId.Value, recorded.Event.GetType()).ShouldEqual((_destination.Value.ToString("D"), typeof(CharacterLootAddonEvidenceRecorded)));
    }

    [Fact]
    public void should_report_one_summary_row_with_the_character_count() =>
        _restored.Summaries!.Single().ShouldEqual(new BackupSectionSummary("lootAddonHistory", 1, 0));

    [Fact]
    public void should_refuse_a_character_that_cannot_be_landed() =>
        _unresolved.Refusal.ShouldEqual("A loot addon history character is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_two_source_characters_landing_on_one_owner() =>
        _twoSourcesOneOwner.Refusal.ShouldEqual("A loot addon history character is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_take_nothing_and_report_no_row_in_a_merge() =>
        (_merged.Events.Count, _merged.Summaries!.Count).ShouldEqual((0, 0));
}
