using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Journalator;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Selling.Outcomes;

/// <summary>Captures first-seen timestamps from new imports, not from the ingested record's outcome clock.</summary>
[Reactor("capture-selling-evidence-ingestion")]
[StartAtTail]
[OnceOnly]
internal sealed class SellingEvidenceIngestion(MarketAnalyticsStore analytics, SellingEvidenceClock evidence, IEventLog log, IEventTypes eventTypes, RetiredSources retired) : IReactor
{
    public async Task Journalator(JournalatorAuctionLogImported imported, EventContext context)
    {
        if (imported.Source == JournalatorFile.Source && Guid.TryParse(context.EventSourceId.Value, out var workspace) &&
            !await retired.IsRetired(new WorkspaceId(workspace)))
            await evidence.Record(new(workspace), SellingEvidenceClock.Journalator, imported.Rows.Select(row => row.Key), context.Occurred, CancellationToken.None);
    }

    public Task Sold(PersonalAuctionSaleObserved observed, EventContext context) =>
        RecordMail(observed.WorkspaceId, observed.IsDemo, context);

    public Task Expired(PersonalAuctionExpiryObserved observed, EventContext context) =>
        RecordMail(observed.WorkspaceId, observed.IsDemo, context);

    public Task Cancelled(PersonalAuctionCancellationObserved observed, EventContext context) =>
        RecordMail(observed.WorkspaceId, observed.IsDemo, context);

    async Task RecordMail(WorkspaceId workspace, bool isDemo, EventContext context)
    {
        if (!analytics.IsAvailable || isDemo || !Guid.TryParse(context.EventSourceId.Value, out var mail)) return;

        if (await retired.IsRetired(workspace) || await retired.IsRetired(context.EventSourceId)) return;

        // Atlas mail may be re-emitted on import. An old stream must not acquire a new timestamp on reimport.
        var filter = new EventSequenceFilter(context.EventSourceId, EventTypes:
            [eventTypes.GetEventTypeFor(typeof(PersonalAuctionSaleObserved)), eventTypes.GetEventTypeFor(typeof(PersonalAuctionExpiryObserved)),
                eventTypes.GetEventTypeFor(typeof(PersonalAuctionCancellationObserved))]);
        var first = await log.GetPage(EventSequencePageRequest.Forward(null, 1, filter), CancellationToken.None);
        if (first.Events.SingleOrDefault()?.Context.SequenceNumber == context.SequenceNumber)
            await evidence.Record(workspace, SellingEvidenceClock.AtlasMail, [mail], context.Occurred, CancellationToken.None);
    }
}
