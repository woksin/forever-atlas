using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_SyndicatorFile;

public class when_parsing_the_fixture : Specification
{
    SyndicatorFile _file = null!;
    SyndicatorCharacter _juniper = null!;
    SyndicatorCharacter _alder = null!;

    void Because()
    {
        SyndicatorFile.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables", "Syndicator.v2.lua")))
            .TryGetResult(out _file!).ShouldBeTrue();
        _juniper = _file.Characters.Single(character => character.Name == "DemoJuniper");
        _alder = _file.Characters.Single(character => character.Name == "DemoAlder");
    }

    [Fact]
    public void should_leave_out_the_character_without_inventory() => _file.Characters.Count.ShouldEqual(2);

    [Fact]
    public void should_read_bag_stacks_across_bags() =>
        string.Join("|", _juniper.Sections.Bags!.Items!.Select(item => $"{item.ItemId}x{item.Quantity}")).ShouldEqual("4306x20|2589x3|6948x1");

    [Fact]
    public void should_read_bank_mail_auctions_and_money() =>
        (_juniper.Sections.Bank!.Items!.Single().Quantity, _juniper.Sections.Mail!.Items!.Single().Quantity,
            _juniper.Sections.Auctions!.Listings!.Single().Quantity, _juniper.Sections.Currency!.Copper!.Value)
            .ShouldEqual((5, 4, 10, 240001L));

    [Fact]
    public void should_leave_every_section_undated_and_partial() =>
        new (SectionCompleteness, DateTimeOffset?)[]
        {
            (_juniper.Sections.Bags!.Completeness, _juniper.Sections.Bags.ObservedAt),
            (_juniper.Sections.Bank!.Completeness, _juniper.Sections.Bank.ObservedAt),
            (_juniper.Sections.Mail!.Completeness, _juniper.Sections.Mail.ObservedAt),
            (_juniper.Sections.Auctions!.Completeness, _juniper.Sections.Auctions.ObservedAt),
            (_juniper.Sections.Currency!.Completeness, _juniper.Sections.Currency.ObservedAt)
        }.All(section => section is (SectionCompleteness.Partial, null)).ShouldBeTrue();

    [Fact]
    public void should_not_report_an_unseen_bank_empty_mail_or_zero_money() =>
        (_alder.Sections.Bank, _alder.Sections.Mail, _alder.Sections.Auctions, _alder.Sections.Currency)
            .ShouldEqual(((ExportedInventory?)null, (ExportedInventory?)null, (ExportedAuctions?)null, (ExportedCurrency?)null));

    [Fact]
    public void should_import_the_currency_balance_and_count_the_unsupported_rows() =>
        (_juniper.Sections.Currency!.Currencies!.Single(), _file.Skipped.Sum(skipped => skipped.Count))
            .ShouldEqual((new ObservedCurrency(1901, null, 12), 5));

    [Fact]
    public void should_not_carry_guild_names_or_item_links() =>
        JsonSerializer.Serialize(_file).Contains("Synthetic", StringComparison.Ordinal).ShouldBeFalse();
}
