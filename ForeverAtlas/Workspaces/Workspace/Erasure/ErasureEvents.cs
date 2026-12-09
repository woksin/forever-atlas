using Cratis.Chronicle.Events;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

public enum OwnerProof { DirectLoopback, HostCode }

public enum ErasureStage { Requested, Planned, Redacting, Repairing, Verifying, CompletedWithResiduals, Failed }

public enum ErasureFailure { UnclassifiedSource, IndexBehind, PlanChanged, SourceNotSealed, OperationFailed }

public enum ErasureResidual
{
    ChronicleRedactionMarkers,
    SharedMarketObservations,
    UnresolvedSharedKeys,
    BackupsAndSnapshots,
    DownloadedExportsAndBundles,
    ConnectorFiles,
    ConnectorWtfBackups,
    CrashReportsAndLogs,
    SqliteFreePagesAndWal,
    UnredactedEvents,
    ProjectionReplayUnverified,
    ReactorRepairUnverified,
    FailedObserverPartitions,
    WorkspaceReadModels,
    WorkspaceDerivedStores,
    ConnectorCredentialDigest
}

public enum ConnectorCleanup { Pending, Confirmed }

public enum RepairKind { Projection, Reactor }

public record ErasureSource(string Id, ulong FirstSequence, ulong LastSequence, bool Exclusive, ulong[] SequencesToRedact);

public record ErasureRepair(string ObserverId, string EventSequenceId, RepairKind Kind, string[] Sources);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-requested")]
public record WorkspaceErasureRequested(Guid ErasureId, DateTimeOffset RequestedAt, OwnerProof OwnerProof);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-sources-planned")]
public record WorkspaceErasureSourcesPlanned(
    Guid ErasureId, int SourceCount, string PlanDigest, ulong PlannedThrough, ErasureSource[] Sources, ErasureRepair[] Repairs);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-redaction-started")]
public record WorkspaceErasureRedactionStarted(Guid ErasureId);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-redaction-submitted")]
public record WorkspaceErasureRedactionSubmitted(Guid ErasureId, int SubmittedCount);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-verification-started")]
public record WorkspaceErasureVerificationStarted(Guid ErasureId);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-verified")]
public record WorkspaceErasureVerified(Guid ErasureId, int RedactedSourceCount, Dictionary<ErasureResidual, int> ResidualCounts);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-completed")]
public record WorkspaceErasureCompleted(Guid ErasureId, DateTimeOffset CompletedAt, ErasureResidual[] Residuals, ConnectorCleanup ConnectorCleanup);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-failed")]
public record WorkspaceErasureFailed(Guid ErasureId, ErasureStage Stage, ErasureFailure Reason);

[OwnedBy(EventOwnership.Global)]
[EventType("workspace-erasure-retry-requested")]
public record WorkspaceErasureRetryRequested(Guid ErasureId);

[OwnedBy(EventOwnership.Global)]
[EventType("connector-workspace-cleanup-confirmed")]
public record ConnectorWorkspaceCleanupConfirmed(Guid ErasureId, int RemovedFileCount, int SkippedOutOfScopeCount);

[OwnedBy(EventOwnership.Global)]
[EventType("connector-cleanup-credential-removed")]
public record ConnectorCleanupCredentialRemoved(Guid ErasureId);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("workspace-source-retired")]
public record WorkspaceSourceRetired(WorkspaceId WorkspaceId, Guid ErasureId);
