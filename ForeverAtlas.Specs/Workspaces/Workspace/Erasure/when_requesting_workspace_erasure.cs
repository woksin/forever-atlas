using System.Collections.Immutable;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure;

public class when_requesting_workspace_erasure
{
    [Theory]
    [InlineData("ERASE", false, false, "NotDeleted")]
    [InlineData("DELETE", true, false, "InvalidConfirmation")]
    [InlineData("erase", true, false, "InvalidConfirmation")]
    [InlineData("ERASE ", true, false, "InvalidConfirmation")]
    [InlineData("ERASE", true, true, "AlreadyRequested")]
    [InlineData("ERASE", true, false, "Accepted")]
    public async Task should_only_record_an_owner_request_for_a_deleted_workspace_once(string confirmation, bool deleted, bool requested, string expected)
    {
        // Given a workspace stream and its durable erasure journal.
        var workspace = Guid.NewGuid();
        var log = Substitute.For<IEventLog>();
        var store = Substitute.For<IEventStore>();
        var types = Substitute.For<IEventTypes>();
        store.EventLog.Returns(log);
        store.EventTypes.Returns(types);
        var tombstoneType = new EventType("workspace-deleted", EventTypeGeneration.First);
        types.GetEventTypeFor(typeof(WorkspaceDeleted)).Returns(tombstoneType);
        log.GetForEventSourceIdAndEventTypes(workspace, Arg.Any<IEnumerable<EventType>>()).Returns(deleted
            ? ImmutableList.Create(AppendedEvent.EmptyWithContent(new WorkspaceDeleted())) : ImmutableList<AppendedEvent>.Empty);
        var entries = requested ? ImmutableList.Create(AppendedEvent.EmptyWithContent(new WorkspaceErasureRequested(Guid.NewGuid(), DateTimeOffset.UnixEpoch, OwnerProof.DirectLoopback)))
            : ImmutableList<AppendedEvent>.Empty;
        log.GetFromSequenceNumber(EventSequenceNumber.First, ErasureJournal.Source(workspace)).Returns(entries);
        log.Append(Arg.Any<EventSourceId>(), Arg.Any<object>()).Returns(new AppendResult());

        // When the owner submits an erasure request.
        var outcome = await new EraseWorkspace(workspace, confirmation).Handle(OwnerProof.HostCode, new ErasureJournal(store), store, TimeProvider.System);

        // Then only the accepted request is persisted, without the proof secret.
        Assert.Equal(expected, outcome.ToString());
        if (outcome == EraseOutcome.Accepted)
            await log.Received(1).Append(ErasureJournal.Source(workspace), Arg.Is<WorkspaceErasureRequested>(entry => entry.OwnerProof == OwnerProof.HostCode));
        else
            await log.DidNotReceive().Append(Arg.Any<EventSourceId>(), Arg.Any<object>());
    }
}
