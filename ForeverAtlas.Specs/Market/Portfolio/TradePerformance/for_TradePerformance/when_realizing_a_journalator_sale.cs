using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Portfolio.TradePerformance;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Portfolio.TradePerformance.for_TradePerformance;

public class when_realizing_a_journalator_sale : Specification
{
    [Theory]
    [InlineData(1, 140)]
    [InlineData(3, null)]
    public void should_report_margin_only_with_sufficient_item_basis(int sold, int? expectedMargin)
    {
        var at = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);
        var character = new CharacterDetail(CharacterId.New(), WorkspaceId.New(), "Juniper", "Mage", "Human", 35, "Alliance", "EU", "PvE", at, false, []);
        JournalatorCharacterLog log = new("synthetic", character.Id, "journalator", [
            new(Guid.NewGuid(), JournalatorRowKind.AuctionPurchase, at.AddDays(-1), "Cloth", 321, 2, 200),
            new(Guid.NewGuid(), JournalatorRowKind.AuctionSale, at, "Cloth", 321, sold, 250, 10, 20)
        ]);
        var history = TradingHistory.FromLedger([], [], [], null, [], [log]);
        var result = TradingPerformanceMath.Build(7, TimeZoneInfo.Utc, at, [], [], [character], history);
        var item = result.Rows.Single();
        item.ItemId.ShouldEqual((int?)321);
        item.Sales!.NetCopper.ShouldEqual(240m);
        item.Sales.MarginCopper.ShouldEqual((decimal?)expectedMargin);
    }
}
