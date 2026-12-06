using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Status;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_resuming_erasure
{
    [Fact]
    public void should_return_to_the_durable_plan_and_not_inherit_unverified_completion()
    {
        var id = Guid.NewGuid();
        object[] history =
        [
            new WorkspaceErasureRequested(id, DateTimeOffset.UnixEpoch, OwnerProof.DirectLoopback),
            new WorkspaceErasureSourcesPlanned(id, 1, "digest", 20, [new("source", 10, 15, true, [10, 15])],
                [new("projection", "event-log", RepairKind.Projection, ["source"])]),
            new WorkspaceErasureRedactionStarted(id), new WorkspaceErasureRedactionSubmitted(id, 1),
            new WorkspaceErasureVerificationStarted(id),
            new WorkspaceErasureVerified(id, 0, new() { [ErasureResidual.UnredactedEvents] = 1 }),
            new WorkspaceErasureCompleted(id, DateTimeOffset.UnixEpoch, [ErasureResidual.UnredactedEvents], ConnectorCleanup.Pending)
        ];

        Assert.Equal(ErasureStage.CompletedWithResiduals, WorkspaceErasureStatus.From(history)!.Stage);
        var retry = WorkspaceErasureStatus.From([.. history, new WorkspaceErasureRetryRequested(id), new WorkspaceErasureFailed(Guid.NewGuid(), ErasureStage.Redacting, ErasureFailure.OperationFailed)])!;
        Assert.Equal(ErasureStage.Planned, retry.Stage);
        Assert.Equal(1, retry.SourceCount);
        Assert.Empty(retry.Residuals);
    }
}
