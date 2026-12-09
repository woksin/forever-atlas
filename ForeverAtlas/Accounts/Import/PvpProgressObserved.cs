using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("pvp-progress-observed")]
public record PvpProgressObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, SourceName Source, ExportedPvpProgress Progress);
