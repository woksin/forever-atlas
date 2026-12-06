using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Exporting;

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

internal sealed record FarmSessionBackupKeys(HashSet<Guid> PortableIds, HashSet<Guid> StreamIds, int OwnedCount)
{
    internal static FarmSessionBackupKeys Empty { get; } = new([], [], 0);

    internal static async Task<FarmSessionBackupKeys> ReadAsync(
        WorkspaceId workspace, IReadModels models, FarmSessionBackupIndex? index, CancellationToken cancellationToken)
    {
        var projected = await models.Current<FarmSession>(session => session.WorkspaceId == workspace).WaitAsync(cancellationToken);
        var indexed = (index?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        var owned = indexed.Keys.Concat(projected.Where(session => !session.IsSample && session.CharacterId is not null)
            .Select(session => session.Id.Value)).ToHashSet();
        // Unmatched addon sessions cannot be backed up, but their streams still cannot be replayed into.
        return new(owned.Select(id => indexed.GetValueOrDefault(id, id)).ToHashSet(),
            [.. indexed.Keys, .. projected.Select(session => session.Id.Value)], owned.Count);
    }

    internal static FarmSessionId StreamFor(WorkspaceId workspace, FarmSessionExport session, CharacterId? owner)
    {
        if (session.SourceSessionKey is { } sourceKey) return FarmSessionId.For(workspace, session.Source, sourceKey);
        if (owner is not null && session.Facts.FirstOrDefault(fact => fact.Data is FarmSessionEnded or FarmSessionEndedWithoutValuation) is { } end)
            return FarmSessionId.For(workspace, FarmSessionSource.Manual, LoggedSessionTranslation.ManualKey(owner, session.StartedAt, end.At));
        return ObservationIdentifier.For("workspace-farm-session", workspace, session.Id.ToString("N"));
    }
}

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddFarmSessions()
        {
            if (export.FarmSessions is not { Length: > 0 } sessions) return null;
            if (sessions.Length > WorkspaceImportLimits.MaxFarmSessions) return $"The farm sessions section {Invalid}";

            var held = farmSessionKeys ?? FarmSessionBackupKeys.Empty;
            var seen = new HashSet<Guid>();
            var seenStreams = held.StreamIds.ToHashSet();
            var restored = 0;
            foreach (var session in sessions)
            {
                if (session is null || !session.IsValid() || !seen.Add(session.Id)) return $"A farm session entry {Invalid}";
                if (held.PortableIds.Contains(session.Id)) continue;
                var owner = Entered(session.CharacterId);
                if (!IsActiveOwner(owner) || IsLinkedAway(session.CharacterId))
                {
                    Warn(WorkspaceImportWarnings.FarmSessionCharacterUnavailable);
                    continue;
                }
                var stream = FarmSessionBackupKeys.StreamFor(workspace, session, owner);
                if (!seenStreams.Add(stream.Value)) continue;
                if (held.OwnedCount + restored >= WorkspaceImportLimits.MaxFarmSessions) return $"The farm sessions section {Invalid}";
                var start = new FarmSessionStarted(workspace, owner, session.RouteId is { } route ? new FarmRouteId(route) : null,
                    session.Source, session.SourceSessionKey);
                Events.Add(new(stream, start) { Occurred = session.StartedAt });
                Events.AddRange(session.Facts.Select(fact => new EventForEventSourceId(stream, fact.Data) { Occurred = fact.At }));
                if (session.AuthoredRouteVersionId is { } versionId)
                {
                    if (_availableRouteLinks.Contains(versionId)) Events.Add(new(stream, new FarmSessionRouteVersionLinked(versionId)));
                    else Warn(WorkspaceImportWarnings.FarmSessionRouteUnavailable);
                }
                Events.Add(new(workspace, new WorkspaceFarmSessionIndexed(new(session.Id, stream.Value))));
                if (export.JournalNotes is { Length: > 0 }) _restoredJournalSessions[session.Id] = (session.CharacterId, stream);
                IndexRestoredFarmCash(session, stream);
                if (TooManyEvents() is { } tooMany) return tooMany;
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.FarmSessions, restored, sessions.Length - restored));
            return null;
        }
    }
}
