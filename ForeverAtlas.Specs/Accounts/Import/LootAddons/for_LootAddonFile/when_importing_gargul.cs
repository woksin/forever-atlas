using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.LootAddons;

namespace ForeverAtlas.Specs.Accounts.Import.LootAddons.for_LootAddonFile;

public class when_importing_gargul : Specification
{
    readonly CharacterId _juniper = new(Guid.NewGuid());
    readonly CharacterId _alder = new(Guid.NewGuid());
    LootAddonFile.MatchedEntry[] _entries = null!;
    int _unmatched;
    string[] _refreshedIds = null!;

    void Because()
    {
        var roster = new LootAddonRoster([new(_juniper, "DemoJuniper", "Example Realm"), new(_alder, "DemoAlder", "Example Realm"),
            new(new(Guid.NewGuid()), "DemoAlder", "Second Realm")]);
        var file = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "Gargul.v8.1.4.lua"));
        LootAddonFile.Parse(LootAddonFile.Gargul, file).TryGetResult(out var parsed).ShouldBeTrue();
        var matched = LootAddonFile.Match(LootAddonFile.Gargul, parsed!, roster);
        _entries = [.. matched.Entries];
        _unmatched = matched.UnmatchedReserveRows;

        var refreshed = file.Replace("updatedAt = 1735862400", "updatedAt = 1735948800", StringComparison.Ordinal)
            .Replace("raidStartsAt = 1735776000", "raidStartsAt = 1736035200", StringComparison.Ordinal);
        LootAddonFile.Parse(LootAddonFile.Gargul, refreshed).TryGetResult(out var changed).ShouldBeTrue();
        _refreshedIds = [.. LootAddonFile.Match(LootAddonFile.Gargul, changed!, roster).Entries
            .Where(match => match.Entry.IsSoftReserve).Select(match => match.Entry.RecordId)];
    }

    [Fact]
    public void should_use_the_explicit_item_id_and_off_spec_flag_for_the_qualified_winner()
    {
        var award = _entries.Single(match => !match.Entry.IsSoftReserve);
        (award.Owner, award.Entry.ItemId, award.Entry.Date, award.Entry.Instance, award.Entry.Response)
            .ShouldEqual((_juniper, 19019, "2025-01-01", (string?)null, "Off spec"));
    }

    [Fact]
    public void should_read_unique_short_and_qualified_reserves_without_hard_reserves() =>
        _entries.Where(match => match.Entry.IsSoftReserve).Select(match => (match.Owner, match.Entry.ItemId)).ToHashSet()
            .SetEquals([(_juniper, 18832), (_juniper, 19352), (_alder, 18832)]).ShouldBeTrue();

    [Fact]
    public void should_count_unmatched_recipient_rows_not_items() => _unmatched.ShouldEqual(2);

    [Fact]
    public void should_use_the_scheduled_raid_date_for_reserves() =>
        _entries.Where(match => match.Entry.IsSoftReserve).All(match => match.Entry.Date == "2025-01-02").ShouldBeTrue();

    [Fact]
    public void should_keep_reserve_identity_when_metadata_dates_change() =>
        _entries.Where(match => match.Entry.IsSoftReserve).Select(match => match.Entry.RecordId).ToHashSet().SetEquals(_refreshedIds).ShouldBeTrue();

    [Fact]
    public void should_not_return_names_notes_or_source_ids() =>
        JsonSerializer.Serialize(_entries).Contains("Synthetic", StringComparison.Ordinal).ShouldBeFalse();
}
