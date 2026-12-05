using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.for_ImportTranslation;

public class when_translating_auction_mail : Specification
{
    readonly WorkspaceId _workspace = new(new Guid("fcd1e883-abd4-42ee-80a0-e2c3b378d347"));
    readonly DateTimeOffset _seenAt = new(2025, 12, 4, 12, 0, 0, TimeSpan.Zero);
    AccountExport _export = null!;
    EventForEventSourceId[] _first = [];
    EventForEventSourceId[] _again = [];

    void Establish() => _export = new(
        1, "export:one", "fixture-device", "fixture-account", new("test", "1", 1),
        new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), _seenAt,
        [new("source-key", "Fixture Priest", "Priest", null, 12, null, _seenAt,
            new(AuctionMail: new(SectionCompleteness.Partial, _seenAt,
            [
                new("sale:1", AuctionMailKind.Sale, false, "Fixture Cloth", null, 20, 10000, null, 100, 500, _seenAt, null),
                new("sale:2", AuctionMailKind.Sale, true, "Fixture Cloth", null, 20, 10000, null, 100, 500, _seenAt, null),
                new("buy:1", AuctionMailKind.Purchase, false, "Fixture Ore", 2770, 5, 3000, 3000, null, null, _seenAt, null),
                new("sale:1", AuctionMailKind.Sale, false, "Fixture Cloth", null, 20, 10000, null, 100, 500, _seenAt, null)
            ])))]);

    void Because()
    {
        _first = ImportTranslation.Translate(_workspace, _export, isDemo: false).Skip(2).ToArray();
        _again = ImportTranslation.Translate(_workspace, _export with { BatchId = "export:two" }, isDemo: false).Skip(2).ToArray();
    }

    [Fact] public void should_record_each_invoice_once() => _first.Length.ShouldEqual(3);
    [Fact] public void should_record_what_the_sale_mail_delivered() => ((PersonalAuctionSaleObserved)_first[0].Event).Net.Value.ShouldEqual(9600);
    [Fact] public void should_keep_the_notice_pending() => ((PersonalAuctionSaleObserved)_first[1].Event).IsPending.ShouldBeTrue();
    [Fact] public void should_record_the_price_paid_for_a_purchase() => ((PersonalAuctionPurchaseObserved)_first[2].Event).Cost.Value.ShouldEqual(3000);
    [Fact] public void should_address_the_same_invoices_in_a_later_import() => _again.Select(entry => entry.EventSourceId).SequenceEqual(_first.Select(entry => entry.EventSourceId)).ShouldBeTrue();
}
