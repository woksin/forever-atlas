using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Erasure.for_ErasureJob;

public class when_sealing_an_exclusive_source : Specification
{
    [Fact]
    public async Task should_record_retirement_before_closing_the_source_so_the_command_check_sees_it()
    {
        await using var scenario = new CommandScenario<CheckSourceRetirement>();
        var store = (IEventStore)scenario.Services.Single(service => service.ServiceType == typeof(IEventStore)).ImplementationInstance!;
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        EventSourceId source = character;
        var erasure = Guid.NewGuid();
        scenario.Given.ForEventSource(source).Events(new CharacterObserved(workspace, ImportBatchId.New(), "fixture", "mage", "Fixture Mage",
            "Mage", "Human", 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false));
        var tail = await store.EventLog.GetTailSequenceNumber(source);
        var job = new ErasureJob(store, null!, null!, null!, TimeProvider.System, null!);

        await job.SealSource(workspace.Value, erasure, new(source.Value, tail.Value, tail.Value, true, [tail.Value]));

        // A completed source refuses appends, so the durable marker on that source had to be recorded before it closed.
        (await store.EventLog.IsStreamCompleted(ClosedStreamScope.ForEventSource(source))).ShouldBeTrue();
        var appended = Assert.Single(await store.EventLog.GetFromSequenceNumber(tail.Value + 1, source));
        Assert.Equal(new WorkspaceSourceRetired(workspace, erasure), Assert.IsType<WorkspaceSourceRetired>(appended.Content));
        var check = await scenario.Execute(new(source), TestContext.Current.CancellationToken);
        check.ShouldBeSuccessful();
        Assert.True(Assert.IsType<bool>(check.ResponsePayload));
    }
}
