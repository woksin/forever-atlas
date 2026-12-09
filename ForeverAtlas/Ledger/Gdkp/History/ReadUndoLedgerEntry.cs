using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Ledger.Gdkp.History;

/// <summary>Reads a ledger entry as a protected baseline for undoing a GDKP cash change. The entry is a source-wide reducer, admitted for protected binding.</summary>
/// <param name="ChangeSource">The ledger entry's stream.</param>
[Command, ProtocolOnly]
internal sealed record ReadUndoLedgerEntry(Guid ChangeSource)
{
    public UndoSnapshot<LedgerEntry> Handle([LookUpBy(nameof(ChangeSource))] LedgerEntry? entry) => UndoReadProtection.Snapshot(entry);
}
