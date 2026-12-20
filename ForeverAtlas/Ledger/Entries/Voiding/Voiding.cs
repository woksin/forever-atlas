using Cratis.Monads;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Entries.Voiding;

/// <summary>
/// Withdraws an entry recorded by mistake. The entry stays in history and leaves every total.
/// </summary>
[Command]
public record VoidLedgerEntry(LedgerEntryId EntryId)
{
    public Result<LedgerEntryVoided, ValidationResult> Handle(LedgerEntry? entry) =>
        entry is { IsVoided: false } && entry.Category is not (LedgerCategory.Gdkp or LedgerCategory.GroupSplitPayout)
            ? new LedgerEntryVoided()
            : ValidationResult.Error("Only an entry that is still in the ledger can be voided.", [nameof(EntryId)]);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("ledger-entry-voided")]
public record LedgerEntryVoided;
