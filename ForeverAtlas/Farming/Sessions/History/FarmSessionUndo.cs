using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Sessions.History;

static class FarmSessionUndo
{
    /// <summary>
    /// Decides the undo of one farm session change against the session as it is: removing the note the change added
    /// when it is still where the change put it, or linking the route version back when the link is still the one the
    /// change left. The route versions are only read for a link that goes back to a version.
    /// </summary>
    /// <param name="workspace">What the workspace of the command holds.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="session">The session as it is.</param>
    /// <param name="routes">Reads the authored routes of the workspace.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        WorkspaceContents workspace, FarmSessionEntry change, FarmSession? session, Func<Task<AuthoredFarmRouteBook?>> routes)
    {
        if (session is null || session.WorkspaceId != workspace.Id) return (null, UndoProblem.StateChanged);

        if (change.Added is { } added)
            return added.Index >= 0 && session.Notes.ElementAtOrDefault(added.Index) == added.Note
                ? (new FarmSessionNoteRemoved(added.Index), null)
                : (null, UndoProblem.StateChanged);

        if (change.Link is not { } link || session is not { IsSample: false, CharacterId: { } owner } ||
            !workspace.CharacterIds.Contains(owner.Value) || session.AuthoredRouteVersionId != link.After?.Value)
            return (null, UndoProblem.StateChanged);

        return link.Before is null || (await routes())?.HasVersion(link.Before.Value) == true
            ? (new FarmSessionRouteVersionLinked(link.Before?.Value), null)
            : (null, UndoProblem.StateChanged);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the state of one
// session stream, and the authored routes of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoFarmSessionHistory(FarmSessionId SessionSource)
{
    public UndoSnapshot<FarmSessionHistory> Handle([LookUpBy(nameof(SessionSource))] FarmSessionHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoFarmSessionState(FarmSessionId SessionSource)
{
    public UndoSnapshot<FarmSession> Handle([LookUpBy(nameof(SessionSource))] FarmSession? session) => UndoReadProtection.Snapshot(session);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoFarmSessionRoutes(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<AuthoredFarmRouteBook> Handle([LookUpBy(nameof(WorkspaceSource))] AuthoredFarmRouteBook? routes) => UndoReadProtection.Snapshot(routes);
}
