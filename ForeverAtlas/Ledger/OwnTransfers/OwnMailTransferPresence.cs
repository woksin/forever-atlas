using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.OwnTransfers;

/// <summary>Whether a completed own-mail transfer remains on its original event source.</summary>
[Passive, ReadModel]
[RemovedWith<WorkspaceItemRemoved>]
[RemovedWith<OwnMailTransferRemovedWithWorkspace>]
public record OwnMailTransferPresence(
    [Key] OwnMailTransferId Id,
    [SetValue<OwnMailTransferCompleted>(true)] bool Completed);
