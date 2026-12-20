using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Ledger.Entries.Recording;

public class when_manually_mutating_owned_cash : Specification
{
    [Theory]
    [InlineData(LedgerCategory.Gdkp)]
    [InlineData(LedgerCategory.GroupSplitPayout)]
    public void should_refuse_the_manual_ledger_paths_for_feature_owned_entries(LedgerCategory category)
    {
        var workspace = WorkspaceId.New();
        var entry = new LedgerEntry(LedgerEntryId.New(), workspace, null, CashDirection.Expense, category, new Copper(100), DateTimeOffset.UtcNow, null);
        new RecordLedgerEntryValidator().Validate(new RecordLedgerEntry(workspace, null, entry.Direction, category, entry.Amount, entry.HappenedAt, null))
            .IsValid.ShouldBeFalse();
        new VoidLedgerEntry(entry.Id).Handle(entry).TryGetResult(out _).ShouldBeFalse();
    }
}
