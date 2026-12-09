using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons;

namespace ForeverAtlas.Specs.Accounts.Import.LootAddons.for_LootAddonFile;

public class when_importing_rc_loot_council : Specification
{
    readonly CharacterId _juniper = new(Guid.NewGuid());
    readonly CharacterId _alder = new(Guid.NewGuid());
    LootAddonFile.MatchedEntry[] _entries = null!;

    void Because()
    {
        var roster = new LootAddonRoster([new(_juniper, "DemoJuniper", "ExampleRealm"), new(_alder, "DemoAlder", "Second Realm")]);
        var file = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "RCLootCouncil.Classic.v1.6.0.lua"));
        LootAddonFile.Parse(LootAddonFile.Council, file).TryGetResult(out var parsed).ShouldBeTrue();
        _entries = [.. LootAddonFile.Match(LootAddonFile.Council, parsed!, roster).Entries];
    }

    [Fact]
    public void should_use_the_bucket_realm_only_for_short_names() =>
        _entries.Select(match => (match.Owner, match.Entry.ItemId)).ToHashSet()
            .SetEquals([(_juniper, 19019), (_juniper, 6948), (_alder, 18832)]).ShouldBeTrue();

    [Fact]
    public void should_preserve_the_civil_date_in_both_formats() =>
        _entries.Where(match => match.Entry.ItemId == 19019).Select(match => match.Entry.Date)
            .SequenceEqual(["2025-01-02", "2025-01-02"]).ShouldBeTrue();

    [Fact]
    public void should_keep_the_same_identity_for_a_repeated_entry_id_despite_different_item_and_time() =>
        _entries.Single(match => match.Entry.ItemId == 6948).Entry.RecordId
            .ShouldEqual(_entries.Single(match => match.Entry.Response == "Main spec").Entry.RecordId);

    [Fact]
    public void should_distinguish_ids_when_two_entries_have_the_same_item_and_time() =>
        _entries.Where(match => match.Entry.ItemId == 19019).Select(match => match.Entry.RecordId).Distinct().Count().ShouldEqual(2);

    [Fact]
    public void should_keep_a_known_instance_and_response() =>
        _entries.Any(match => match.Entry is { ItemId: 19019, Instance: "Molten Core", Response: "Main spec" }).ShouldBeTrue();

    [Fact]
    public void should_split_on_the_last_hyphen_and_never_use_the_note_as_a_response() =>
        _entries.Any(match => match.Entry is { ItemId: 19019, Instance: null, Response: null }).ShouldBeTrue();

    [Fact]
    public void should_not_return_links_notes_or_source_ids() =>
        JsonSerializer.Serialize(_entries).Contains("Synthetic", StringComparison.Ordinal).ShouldBeFalse();
}
