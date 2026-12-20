using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Explore;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Holdings.Search;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Inventory.Explore.for_ExplorerHoldings;

public class when_calculating_cards
{
    static readonly DateTimeOffset _now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
    static readonly CharacterId _character = CharacterId.New();

    [Theory]
    [InlineData(false, null, ExplorerQuality.Unknown)]
    [InlineData(true, null, ExplorerQuality.Unknown)]
    [InlineData(true, 0, ExplorerQuality.Poor)]
    void should_distinguish_unknown_quality_from_poor(bool hasCatalogRow, int? quality, ExplorerQuality expected)
    {
        var snapshot = new AccountSnapshot([], [], [BagHolding(1)], _now);

        var result = ExplorerCards.Calculate(snapshot, hasCatalogRow ? [new(1, _now, "Item", Quality: quality)] : [], new HashSet<int>());

        result.Cards.Single().Quality.ShouldEqual(expected);
    }

    [Fact]
    void should_show_a_gap_instead_of_mail_cards_for_a_character_whose_mail_was_not_observed()
    {
        var alt = new CharacterDetail(_character, WorkspaceId.New(), new("Alt"), null, null, null, null, new("eu"), new("forever"), _now, false, [],
            Mail: new(SectionCompleteness.Unknown, null, [new(1, InventoryLocation.Mail, 1)]));
        var main = alt with { Id = CharacterId.New(), Name = new("Main"), Mail = new(SectionCompleteness.Complete, _now, [new(1, InventoryLocation.Mail, 2)]) };
        var snapshot = AccountSnapshot.From([alt, main], [], [], [], _now);

        var result = ExplorerCards.Calculate(snapshot, [], new HashSet<int>());

        result.Cards.Select(card => card.CharacterId).ShouldEqual([main.Id]);
        result.MailUnobservedFor.ShouldEqual(["Alt"]);
        result.MailGapNote.ShouldEqual(InventoryOverview.MailGap);
    }

    [Theory]
    [InlineData(5_000, false)]
    [InlineData(5_001, true)]
    void should_report_truncation_only_when_a_card_was_omitted(int count, bool isCapped)
    {
        var snapshot = new AccountSnapshot([], [], [.. Enumerable.Range(1, count).Select(BagHolding)], _now);

        var result = ExplorerCards.Calculate(snapshot, [], new HashSet<int>());

        (result.Cards.Length, result.IsCapped).ShouldEqual((5_000, isCapped));
    }

    static Holding BagHolding(int itemId) =>
        new(_character, "Alt", null, itemId, InventoryLocation.Bags, 1, 1, Knowledge.Known, SectionCompleteness.Complete, _now);
}
