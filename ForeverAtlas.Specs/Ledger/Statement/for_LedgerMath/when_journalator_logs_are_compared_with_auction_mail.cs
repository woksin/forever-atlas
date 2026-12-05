using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Ledger.Statement.for_LedgerMath;

public class when_journalator_logs_are_compared_with_auction_mail : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    LedgerStatement _before = default!;
    LedgerStatement _after = default!;

    void Because()
    {
        JournalatorCharacterLog[] journalator = [new("synthetic", _character, "journalator",
        [
            new(Guid.NewGuid(), JournalatorRowKind.AuctionSale, _at, "Cloth", 321, 20, 10000, 100, 500),
            new(Guid.NewGuid(), JournalatorRowKind.AuctionSale, _at, "Ore", 123, 6, 4000, 40, 200),
            new(Guid.NewGuid(), JournalatorRowKind.AuctionPurchase, _at, "Bucket", 999, 1, 3000),
            new(Guid.NewGuid(), JournalatorRowKind.AuctionExpired, _at, "Ore", 123, 6)
        ])];
        AuctionMailOutcome[] mail =
        [
            new(Guid.NewGuid(), _workspace, _character, AuctionMailKind.Sale, "Cloth", 20, 10000, 100, 500, 9600, false, _at.AddDays(-5)) { ItemId = 321 },
            new(Guid.NewGuid(), _workspace, _character, AuctionMailKind.Sale, "Ore", 6, 4500, 40, 205, 4335, true, _at) { ItemId = 123 }
        ];
        _before = LedgerMath.Build(_workspace, [], [], journalator: journalator);
        _after = LedgerMath.Build(_workspace, [], [], auctionMail: mail, journalator: journalator);
    }

    [Fact] public void should_count_the_unmatched_invoice_net_and_the_purchase_cost_before_overlapping_mail_is_seen() =>
        (_before.Account.IncomeCopper, _before.Account.ExpenseCopper).ShouldEqual((13440L, 3000L));

    [Fact] public void should_keep_the_settled_atlas_sale_prefer_the_pending_atlas_notice_and_count_the_unrelated_purchase() =>
        (_after.Account.IncomeCopper, _after.Account.ExpenseCopper).ShouldEqual((9600L, 3000L));

    [Fact] public void should_show_the_suppressed_sales_and_the_expiration_as_journalator_evidence() =>
        (_after.JournalatorEvidence.Length, _after.JournalatorEvidence.Count(row => row.Source == "journalator" && row.SignedCopper.HasValue))
            .ShouldEqual((3, 2));

    [Fact] public void should_show_the_purchase_as_journalator_cash() =>
        _after.Lines.Single(line => line.Origin == LedgerOrigin.Journalator).SignedCopper.ShouldEqual(-3000L);
}
