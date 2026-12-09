using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Ledger.Statement.for_LedgerMath;

public class when_journalator_splits_an_atlas_vendor_sale : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    LedgerStatement _statement = default!;

    void Because()
    {
        FarmSessionView session = new(
            Guid.NewGuid(), _workspace, _character, null, null, FarmSessionSource.AddonTelemetry, FarmSessionState.Ended,
            _at.AddMinutes(-30), _at, null, 0, 1800, [],
            [new(FarmCashKind.Sale, 260, _at, Channel: FarmSaleChannel.Vendor, ItemId: 321, Quantity: 40)], [],
            0, 260, 0, 260, null, 0, null, null, null, null, null, null);
        JournalatorCharacterLog log = new("synthetic", _character, "journalator", [
            new(Guid.NewGuid(), JournalatorRowKind.VendorSale, _at, "Cloth", 321, 20, 130),
            new(Guid.NewGuid(), JournalatorRowKind.VendorSale, _at.AddSeconds(1), "Cloth", 321, 20, 130)
        ]);
        _statement = LedgerMath.Build(_workspace, [], [session], journalator: [log]);
    }

    [Fact] public void should_count_only_the_atlas_vendor_cash() => _statement.Account.IncomeCopper.ShouldEqual(260L);

    [Fact] public void should_show_the_split_trades_as_unmatched_evidence() =>
        _statement.JournalatorEvidence.Count(row => row.IsUnmatchedVendorOverlap).ShouldEqual(2);
}
