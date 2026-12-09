using Cratis.Chronicle.Events;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Opportunities.Ingest;

/// <summary>Replayable SQLite projection. Workspace erasure is idempotent and cannot be undone by late delivery.</summary>
[Reactor("project-opportunity-book-history")]
internal sealed class BookHistoryProjector(AnalyticsBookHistory history) : IReactor
{
    public Task Imported(AuctionScanImportedIntoWorkspace imported, EventContext context) =>
        history.Record(imported, OwnScanBooks.From(imported, context), CancellationToken.None);

    public Task Deleted(WorkspaceDeleted deleted, EventContext context) =>
        Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty
            ? history.DeleteWorkspace(new(workspace), CancellationToken.None)
            : Task.CompletedTask;
}
