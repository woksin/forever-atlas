using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Ledger.Statement.for_LedgerMath;

public class when_own_mail_is_collected : Specification
{
    [Theory]
    [InlineData(0)]
    [InlineData(2500)]
    public void should_show_both_sides_without_counting_an_internal_move_as_income_or_expense(int transferCopper)
    {
        WorkspaceId workspace = Guid.NewGuid();
        var sender = CharacterId.New();
        var recipient = CharacterId.New();
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var receipt = new OwnMailReceipt("fa-sent-1234abcd", at.AddDays(-1), at, transferCopper, [new(2780, 2)]);
        var transfer = new OwnMailTransfer(new(Guid.NewGuid()), workspace, sender, recipient, receipt);
        var sale = new LedgerEntry(LedgerEntryId.New(), workspace, sender, CashDirection.Income, LedgerCategory.VendorSale, 3000, at, null);
        var statement = LedgerMath.Build(workspace, [sale], [], ownTransfers: [transfer]);

        var lines = statement.Lines.Where(line => line.Status == LedgerLineStatus.InternalTransfer).ToArray();
        lines.Length.ShouldEqual(2);
        lines.Single(line => line.CharacterId == sender).SignedCopper.ShouldEqual(-(long)transferCopper);
        lines.Single(line => line.CharacterId == recipient).SignedCopper.ShouldEqual((long)transferCopper);
        statement.Account.IncomeCopper.ShouldEqual(3000L);
        statement.Account.ExpenseCopper.ShouldEqual(0L);
        statement.ByCategory.Single().Category.ShouldEqual(LedgerCategory.VendorSale);
    }
}
