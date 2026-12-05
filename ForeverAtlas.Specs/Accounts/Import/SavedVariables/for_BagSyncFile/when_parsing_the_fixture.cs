using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_BagSyncFile;

public class when_parsing_the_fixture : Specification
{
    static readonly DateTimeOffset _scannedAt = DateTimeOffset.FromUnixTimeSeconds(1798761600);
    BagSyncFile _file = null!;
    BagSyncFile _readBeforeTheScan = null!;
    BagSyncCharacter _juniper = null!;
    BagSyncCharacter _alder = null!;

    void Because()
    {
        var content = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "BagSync.gen3.lua"));
        BagSyncFile.Parse(content, _scannedAt.AddDays(30)).TryGetResult(out _file!).ShouldBeTrue();
        BagSyncFile.Parse(content, _scannedAt.AddDays(-30)).TryGetResult(out _readBeforeTheScan!).ShouldBeTrue();
        _juniper = _file.Characters.Single(character => character.Name == "Demo Juniper");
        _alder = _file.Characters.Single(character => character.Name == "Demo Alder");
    }

    [Fact]
    public void should_leave_out_the_character_without_inventory() => _file.Characters.Count.ShouldEqual(2);

    [Fact]
    public void should_read_bag_stacks_across_bags() =>
        string.Join("|", _juniper.Sections.Bags!.Items!.Select(item => $"{item.ItemId}x{item.Quantity}")).ShouldEqual("4306x20|2589x3|6948x1");

    [Fact]
    public void should_read_bank_mail_and_money() =>
        (_juniper.Sections.Bank!.Items!.Single().Quantity, _juniper.Sections.Mail!.Items!.Single().Quantity, _juniper.Sections.Currency!.Copper!.Value)
            .ShouldEqual((5, 4, 240001L));

    [Fact]
    public void should_read_own_auctions_with_id_and_expiry_in_either_option_order() =>
        string.Join("|", _juniper.Sections.Auctions!.Listings!.Select(listing =>
            $"{listing.ItemId}x{listing.Quantity}#{listing.AuctionId}@{listing.ExpiresAt!.Value.ToUnixTimeSeconds()}"))
            .ShouldEqual("4306x10#7001@1798891200|2589x2#7002@1798894800");

    [Fact]
    public void should_read_named_currencies_with_a_balance() =>
        _juniper.Sections.Currency!.Currencies!.Single().ShouldEqual(new ObservedCurrency(1901, "Synthetic Token", 12));

    [Fact]
    public void should_date_only_the_auctions_and_only_by_the_stored_scan_time() =>
        (_juniper.Sections.Auctions!.ObservedAt, _juniper.Sections.Bags!.ObservedAt, _juniper.Sections.Bank!.ObservedAt,
            _juniper.Sections.Mail!.ObservedAt, _juniper.Sections.Currency!.ObservedAt)
            .ShouldEqual(((DateTimeOffset?)_scannedAt, (DateTimeOffset?)null, (DateTimeOffset?)null, (DateTimeOffset?)null, (DateTimeOffset?)null));

    [Fact]
    public void should_not_use_a_scan_time_from_the_future() =>
        _readBeforeTheScan.Characters.Single(character => character.Name == "Demo Juniper").Sections.Auctions!.ObservedAt.ShouldBeNull();

    [Fact]
    public void should_not_report_an_unseen_bank_empty_mail_unscanned_auctions_or_zero_money() =>
        (_alder.Sections.Bank, _alder.Sections.Mail, _alder.Sections.Auctions, _alder.Sections.Currency)
            .ShouldEqual(((ExportedInventory?)null, (ExportedInventory?)null, (ExportedAuctions?)null, (ExportedCurrency?)null));

    [Fact]
    public void should_not_carry_guild_names_or_ids() =>
        JsonSerializer.Serialize(_file).Contains("Synthetic Guild", StringComparison.Ordinal).ShouldBeFalse();
}
