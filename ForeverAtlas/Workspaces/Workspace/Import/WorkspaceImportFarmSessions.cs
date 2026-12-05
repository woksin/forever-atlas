using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>Portable session id and the stream it was restored to in this workspace.</summary>
public record RestoredFarmSession(Guid SessionId, Guid StreamId);

[EventType("workspace-farm-session-indexed")]
public record WorkspaceFarmSessionIndexed(RestoredFarmSession Entry);

/// <summary>Names restored streams even before their journals project, for duplicate guards and workspace removal.</summary>
[ReadModel]
public record FarmSessionBackupIndex(WorkspaceId Id, RestoredFarmSession[] Entries)
{
    public static FarmSessionBackupIndex Reduce(WorkspaceFarmSessionIndexed indexed, FarmSessionBackupIndex? current, EventContext context)
    {
        var index = current ?? new FarmSessionBackupIndex(new(Guid.Parse(context.EventSourceId.Value)), []);
        return index.Entries.Any(entry => entry.SessionId == indexed.Entry.SessionId)
            ? index
            : index with { Entries = [.. index.Entries, indexed.Entry] };
    }

    public static FarmSessionBackupIndex? Reduce(WorkspaceDeleted deleted, FarmSessionBackupIndex? current) => null;
}

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddFarmSessions()
        {
            if (export.FarmSessions is not { Length: > 0 } sessions) return null;
            if (sessions.Length > WorkspaceImportLimits.MaxFarmSessions) return $"The farm sessions section {Invalid}";

            HashSet<Guid> held = [.. seed?.FarmSessionIds ?? []];
            var seen = new HashSet<Guid>();
            var restored = 0;
            foreach (var session in sessions)
            {
                if (session is null || !session.IsValid() || !seen.Add(session.Id)) return $"A farm session entry {Invalid}";
                if (held.Contains(session.Id)) continue;
                var owner = Entered(session.CharacterId);
                if (!IsActiveOwner(owner) || IsLinkedAway(session.CharacterId))
                {
                    Warn(WorkspaceImportWarnings.FarmSessionCharacterUnavailable);
                    continue;
                }
                if (held.Count >= WorkspaceImportLimits.MaxFarmSessions) return $"The farm sessions section {Invalid}";
                held.Add(session.Id);
                FarmSessionId stream = ObservationIdentifier.For("workspace-farm-session", workspace, session.Id.ToString("N"));
                var start = new FarmSessionStarted(workspace, owner, session.RouteId is { } route ? new FarmRouteId(route) : null,
                    session.Source, session.SourceSessionKey);
                Events.Add(new(stream, start) { Occurred = session.StartedAt });
                Events.AddRange(session.Facts.Select(fact => new EventForEventSourceId(stream, fact.Data) { Occurred = fact.At }));
                Events.Add(new(workspace, new WorkspaceFarmSessionIndexed(new(session.Id, stream.Value))));
                if (TooManyEvents() is { } tooMany) return tooMany;
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.FarmSessions, restored, sessions.Length - restored));
            return null;
        }
    }
}
