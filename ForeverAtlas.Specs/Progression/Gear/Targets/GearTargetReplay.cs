using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Progression.Gear.Targets;

static class GearTargetReplay
{
    internal static async Task<GearTargetList> From(WorkspaceId workspace, params object[] facts)
    {
        using var scenario = new ReadModelScenario<GearTargetList>();
        await scenario.ProcessAppendedEvents([.. facts.Select((fact, index) => new AppendedEvent(EventContext.EmptyWithEventSourceId(workspace) with
        {
            EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()),
            SequenceNumber = (ulong)index,
            Occurred = DateTimeOffset.UnixEpoch
        }, fact))]);
        return scenario.InstanceForEventSourceId(workspace)!;
    }
}
