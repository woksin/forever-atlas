using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Sessions.Ending;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Logging;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>Portable session id and the stream it was restored to in this workspace.</summary>
public record RestoredFarmSession(Guid SessionId, Guid StreamId);

[OwnedBy(EventOwnership.ViaSource)]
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
