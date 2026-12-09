namespace ForeverAtlas.Workspaces.Workspace.Erasure.Status;

internal sealed record WorkspaceErasureStatus(Guid ErasureId, ErasureStage Stage, int SourceCount, int RedactedSourceCount,
    ErasureFailure? Failure, IReadOnlyDictionary<ErasureResidual, int> Residuals, ConnectorCleanup ConnectorCleanup, int ConnectorFilesSkipped = 0)
{
    internal bool NeedsConnectorDigestRemoval => Residuals.ContainsKey(ErasureResidual.ConnectorCredentialDigest);

    internal static WorkspaceErasureStatus? From(IEnumerable<object> events)
    {
        WorkspaceErasureStatus? status = null;
        Guid? digestRemovedFor = null;
        foreach (var entry in events)
        {
            if (entry is ConnectorCleanupCredentialRemoved removed && status is { ConnectorCleanup: ConnectorCleanup.Confirmed } &&
                status.ErasureId == removed.ErasureId)
                digestRemovedFor = removed.ErasureId;
            status = entry switch
            {
                WorkspaceErasureRequested requested => new(requested.ErasureId, ErasureStage.Requested, 0, 0, null, new Dictionary<ErasureResidual, int>(), ConnectorCleanup.Pending),
                WorkspaceErasureSourcesPlanned planned when status?.ErasureId == planned.ErasureId => status with { Stage = ErasureStage.Planned, SourceCount = planned.SourceCount },
                WorkspaceErasureRedactionStarted started when status?.ErasureId == started.ErasureId => status with { Stage = ErasureStage.Redacting },
                WorkspaceErasureRedactionSubmitted submitted when status?.ErasureId == submitted.ErasureId => status with { Stage = ErasureStage.Repairing },
                WorkspaceErasureVerificationStarted started when status?.ErasureId == started.ErasureId => status with { Stage = ErasureStage.Verifying },
                WorkspaceErasureVerified verified when status?.ErasureId == verified.ErasureId => status with { Residuals = verified.ResidualCounts, RedactedSourceCount = verified.RedactedSourceCount },
                WorkspaceErasureCompleted completed when status?.ErasureId == completed.ErasureId => status with { Stage = ErasureStage.CompletedWithResiduals },
                WorkspaceErasureFailed failed when status?.ErasureId == failed.ErasureId => status with { Stage = ErasureStage.Failed, Failure = failed.Reason },
                WorkspaceErasureRetryRequested retry when status?.ErasureId == retry.ErasureId => status with
                {
                    Stage = status.SourceCount == 0 ? ErasureStage.Requested : ErasureStage.Planned,
                    Failure = null, RedactedSourceCount = 0, Residuals = new Dictionary<ErasureResidual, int>()
                },
                ConnectorWorkspaceCleanupConfirmed confirmed when status?.ErasureId == confirmed.ErasureId => status with { ConnectorCleanup = ConnectorCleanup.Confirmed, ConnectorFilesSkipped = confirmed.SkippedOutOfScopeCount },
                _ => status
            };
        }
        if (status is { ConnectorCleanup: ConnectorCleanup.Confirmed } && digestRemovedFor != status.ErasureId)
        {
            var residuals = new Dictionary<ErasureResidual, int>(status.Residuals) { [ErasureResidual.ConnectorCredentialDigest] = 1 };
            return status with { Residuals = residuals };
        }
        return status;
    }

    internal bool IsTerminal => Stage is ErasureStage.Failed or ErasureStage.CompletedWithResiduals;
}
