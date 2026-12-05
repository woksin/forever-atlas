using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Ledger.Entries.Recording;

public class when_recording_cash_for_a_character_in_another_workspace : Specification
{
    [Fact]
    public void should_refuse_to_record_the_cash_flow()
    {
        var selected = new WorkspaceContents(WorkspaceId.New(), false, [CharacterId.New().Value], []);
        var foreign = new WorkspaceContents(WorkspaceId.New(), false, [CharacterId.New().Value], []);
        var command = new RecordLedgerEntry(selected.Id, new CharacterId(foreign.CharacterIds.Single()), CashDirection.Income,
            LedgerCategory.Other, new Copper(100), DateTimeOffset.UnixEpoch, null);

        command.Provide(selected).TryGetResult(out _).ShouldBeFalse();
    }
}
