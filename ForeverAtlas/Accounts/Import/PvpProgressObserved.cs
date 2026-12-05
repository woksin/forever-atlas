using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

[EventType("pvp-progress-observed")]
public record PvpProgressObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, SourceName Source, ExportedPvpProgress Progress);
