using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Events;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

/// <summary>Reads one source's retirement facts in the caller's command unit.</summary>
/// <remarks>With protection on, an absent fact is a protected read, so retirement invalidates the caller's pending append.
/// Under a lower operator cap, still check existing retirement facts and let the caller enforce its own write protection.</remarks>
[Command, ProtocolOnly]
internal sealed record CheckSourceRetirement(EventSourceId Source)
{
    public bool Handle([LookUpBy(nameof(Source))] SourceRetirement? retirement) => retirement is { IsRetired: true };
}
