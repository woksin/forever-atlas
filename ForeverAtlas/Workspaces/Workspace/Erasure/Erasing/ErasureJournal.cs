using Cratis.Chronicle;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Workspaces.Workspace.Erasure.Status;

namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

internal sealed class ErasureJournal(IEventStore store)
{
    const string Prefix = "workspace-erasure/";

    internal static EventSourceId Source(Guid workspace) => new(Prefix + workspace.ToString("D"));

    internal static bool TryWorkspace(string source, out Guid workspace)
    {
        workspace = Guid.Empty;
        return source.StartsWith(Prefix, StringComparison.Ordinal) && Guid.TryParseExact(source.AsSpan(Prefix.Length), "D", out workspace);
    }

    internal async Task<object[]> Read(Guid workspace) => [.. (await store.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, Source(workspace))).Select(entry => entry.Content)];

    internal async Task<WorkspaceErasureStatus?> Status(Guid workspace) => WorkspaceErasureStatus.From(await Read(workspace));

    internal async Task<Guid[]> Workspaces(CancellationToken token)
    {
        var requested = store.EventTypes.GetEventTypeFor(typeof(WorkspaceErasureRequested));
        var workspaces = new HashSet<Guid>();
        EventSequenceNumber? next = EventSequenceNumber.First;
        do
        {
            var page = await store.EventLog.GetPage(EventSequencePageRequest.Forward(next, ErasurePlan.PageSize, new(EventTypes: [requested])), token);
            foreach (var entry in page.Events)
                if (TryWorkspace(entry.Context.EventSourceId.Value, out var workspace)) workspaces.Add(workspace);
            next = page.Next;
        }
        while (next is not null);
        return [.. workspaces];
    }

    internal async Task Append(Guid workspace, object step)
    {
        if (!(await store.EventLog.Append(Source(workspace), step)).IsSuccess) throw new ErasureRefused(ErasureFailure.OperationFailed);
    }
}
