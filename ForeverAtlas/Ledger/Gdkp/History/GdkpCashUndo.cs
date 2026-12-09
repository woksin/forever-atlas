using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Ledger.Gdkp.History;

/// <summary>
/// Decides the undo of one change to a GDKP entry: the single event that writes the earlier entry back to its stream,
/// or the reason it is refused. The earlier entry is put back exactly or nothing is written.
/// </summary>
static class GdkpCashUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        WorkspaceId workspace, WorkspaceContents contents, GdkpCashEntry change, LedgerEntry? current, Func<Guid, Task<CharacterDetail?>> character)
    {
        if (current is not { Category: LedgerCategory.Gdkp } || current.WorkspaceId != workspace || current != change.After)
            return (null, UndoProblem.StateChanged);
        if (change.Kind == RecentChangeKind.GdkpCashRecorded) return (new LedgerEntryVoided(), null);
        if (change.Before is not { } before) return (null, UndoProblem.GdkpPriorMissing);
        if (!await CanRestoreOwner(before.CharacterId, workspace, contents, character)) return (null, UndoProblem.GdkpOwnerGone);

        if (change.Kind == RecentChangeKind.GdkpCashVoided) return (new GdkpCashUnvoided(), null);
        if (before.Description is not { } raid) return (null, UndoProblem.GdkpPriorMissing);
        return (new GdkpCashRevised(before.CharacterId, new(raid), new(GdkpRaidDate.FromLedgerDate(before.HappenedAt)),
            before.Direction, before.Amount), null);
    }

    static async Task<bool> CanRestoreOwner(
        CharacterId? owner, WorkspaceId workspace, WorkspaceContents contents, Func<Guid, Task<CharacterDetail?>> character)
    {
        if (owner is null) return true;
        if (!contents.CharacterIds.Contains(owner.Value)) return false;
        return await character(owner.Value) is { RetiredAt: null } found && found.WorkspaceId == workspace;
    }
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of one GDKP entry's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoGdkpCashHistory(Guid ChangeSource)
{
    public UndoSnapshot<GdkpCashHistory> Handle([LookUpBy(nameof(ChangeSource))] GdkpCashHistory? history) => UndoReadProtection.Snapshot(history);
}
