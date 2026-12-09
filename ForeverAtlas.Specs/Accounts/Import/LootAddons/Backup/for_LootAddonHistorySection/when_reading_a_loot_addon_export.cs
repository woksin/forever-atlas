using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import.LootAddons.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Accounts.Import.LootAddons.Backup.for_LootAddonHistorySection;

public class when_reading_a_loot_addon_export : Specification
{
    static readonly string Entry = $$"""{"recordId":"{{new string('A', 64)}}","source":"gargul","itemId":19019,"date":"2031-06-01","isSoftReserve":false}""";
    static readonly string Character = "0b0b0b0b-0000-4000-8000-000000000001";
    LootAddonHistorySection _section = null!;
    string? _validRefusal;
    string? _duplicateRecordRefusal;
    string? _duplicateCharacterRefusal;
    string? _emptyEntriesRefusal;
    string? _overCapRefusal;
    string? _nullSectionRefusal;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        _validRefusal = Refusal($$"""[{"characterId":"{{Character}}","entries":[{{Entry}}]}]""");
        _duplicateRecordRefusal = Refusal($$"""[{"characterId":"{{Character}}","entries":[{{Entry}},{{Entry}}]}]""");
        _duplicateCharacterRefusal = Refusal($$"""[{"characterId":"{{Character}}","entries":[{{Entry}}]},{"characterId":"{{Character}}","entries":[{{Entry}}]}]""");
        _emptyEntriesRefusal = Refusal($$"""[{"characterId":"{{Character}}","entries":[]}]""");
        _overCapRefusal = Refusal($$"""[{"characterId":"{{Character}}","entries":[{{string.Join(',', Enumerable.Repeat(Entry, 351))}}]}]""");
        _nullSectionRefusal = Refusal("null");
    }

    string? Refusal(string section)
    {
        _ = WorkspaceImportFile.Read(File(section), BackupJson.Options, out var refusal, BackupOwnerCatalog.With([_section]));
        return refusal;
    }

    static string File(string section) => $$"""{"schemaVersion":2,"isDemo":false,"accountExports":[],"lootAddonHistory":{{section}}}""";

    [Fact]
    public void should_accept_a_valid_history() => _validRefusal.ShouldBeNull();

    [Fact]
    public void should_accept_an_explicit_null_as_absent() => _nullSectionRefusal.ShouldBeNull();

    [Fact]
    public void should_refuse_invalid_or_duplicate_history()
    {
        var expected = "The file contains invalid or duplicate loot addon history.";
        new[] { _duplicateRecordRefusal, _duplicateCharacterRefusal, _emptyEntriesRefusal }.ShouldEqual([expected, expected, expected]);
    }

    [Fact]
    public void should_refuse_more_entries_than_one_character_holds() =>
        _overCapRefusal.ShouldEqual("The section lootAddonHistory.entries holds more than can be imported, so nothing was imported.");
}
