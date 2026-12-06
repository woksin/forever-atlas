using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Diff;

// Only read scoped batch/character streams. Modern imports have a closing workspace index event;
// older ones can still be found through the roster's batch membership and the observations' batch IDs.
internal sealed class BatchObservations(IEventLog log, IEventTypes eventTypes)
{
    public async Task<BatchHeader?> Header(ImportBatch batch, CancellationToken cancellationToken)
    {
        var filter = new EventSequenceFilter(batch.Id, EventTypes: [eventTypes.GetEventTypeFor(typeof(AccountExportImported))]);
        var page = await log.GetPage(EventSequencePageRequest.Forward(null, 1, filter), cancellationToken);
        var recorded = page.Events.SingleOrDefault();
        return recorded?.Content is AccountExportImported imported && imported.WorkspaceId == batch.WorkspaceId
            ? new(batch, imported.AccountAlias, recorded.Context.SequenceNumber)
            : null;
    }

    public async Task<BatchHeader?> Previous(BatchHeader current, ImportBatch[] history, CancellationToken cancellationToken)
    {
        if (current.Alias == AccountAlias.Unknown) return null;

        var earlier = history.Where(batch => IsCandidate(batch, current.Batch));
        foreach (var simultaneous in earlier.GroupBy(batch => batch.ImportedAt).OrderByDescending(group => group.Key))
        {
            // Append order breaks ties in recorded import time, not the export's clock or generation.
            var headers = new List<BatchHeader>();
            foreach (var batch in simultaneous)
            {
                if (await Header(batch, cancellationToken) is { } candidate) headers.Add(candidate);
            }

            var latest = headers.Where(candidate => candidate.Alias == current.Alias && candidate.Sequence.Value < current.Sequence.Value)
                .MaxBy(candidate => candidate.Sequence.Value);
            if (latest is not null) return latest;
        }
        return null;
    }

    static bool IsCandidate(ImportBatch candidate, ImportBatch current) =>
        candidate.Id != current.Id && candidate.SourceName == current.SourceName &&
        candidate.IsDemo == current.IsDemo && candidate.ImportedAt <= current.ImportedAt;

    public async Task<BatchCharacter[]> Read(WorkspaceContents workspace, BatchHeader header, CharacterDetail[] roster, CancellationToken cancellationToken)
    {
        var (streams, until) = await StreamsFor(workspace, header, roster, cancellationToken);
        var types = SectionSample.EventTypes.Select(eventTypes.GetEventTypeFor).ToArray();
        var result = new List<BatchCharacter>();
        foreach (var chunk in streams.Distinct().Chunk(8))
        {
            var entries = await Task.WhenAll(chunk.Select(id => ReadCharacterStream(header, id, types, until, cancellationToken)));
            result.AddRange(entries.SelectMany(characters => characters));
        }
        return [.. result.GroupBy(character => character.Id).Select(group => group.Last())];
    }

    internal async Task<(Guid[] Streams, EventSequenceNumber? Until)> StreamsFor(
        WorkspaceContents workspace, BatchHeader header, CharacterDetail[] roster, CancellationToken cancellationToken)
    {
        var index = workspace.BatchIds.Contains(header.Batch.Id.Value) ? await FindIndex(workspace, header, cancellationToken) : null;
        return index is not null
            ? (index.CharacterIds, index.Sequence)
            : ([.. roster.Where(character => character.Batches.Contains(header.Batch.Id)).Select(character => character.Id.Value)], null);
    }

    async Task<BatchIndex?> FindIndex(WorkspaceContents workspace, BatchHeader batch, CancellationToken cancellationToken)
    {
        var filter = new EventSequenceFilter(workspace.Id, EventTypes: [eventTypes.GetEventTypeFor(typeof(WorkspaceImportIndexed))]);
        await foreach (var recorded in ReadPages(batch.Sequence, null, filter, cancellationToken))
        {
            if (recorded.Content is WorkspaceImportIndexed index && index.BatchId == batch.Batch.Id)
                return new(index.CharacterIds, recorded.Context.SequenceNumber);
        }
        return null;
    }

    async Task<BatchCharacter[]> ReadCharacterStream(
        BatchHeader batch, Guid id, EventType[] types, EventSequenceNumber? until, CancellationToken cancellationToken)
    {
        var result = new List<BatchCharacter>();
        BatchCharacter? active = null;
        var filter = new EventSequenceFilter(new CharacterId(id), EventTypes: types);
        await foreach (var recorded in ReadPages(batch.Sequence, until, filter, cancellationToken))
        {
            if (recorded.Content is CharacterObserved observed)
            {
                active = observed.ImportBatchId == batch.Batch.Id && observed.WorkspaceId == batch.Batch.WorkspaceId
                    ? new BatchCharacter(observed) : null;
                if (active is not null) result.Add(active);
            }
            else
            {
                active?.Add(recorded.Content, batch.Batch.Id);
            }
        }
        foreach (var character in result) character.Finish();
        return [.. result];
    }

    internal async IAsyncEnumerable<AppendedEvent> ReadPages(EventSequenceNumber? from, EventSequenceNumber? until, EventSequenceFilter filter,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        EventSequenceNumber? next = from;
        do
        {
            var page = await log.GetPage(new(next, 128, Until: until, Filter: filter), cancellationToken);
            foreach (var recorded in page.Events) yield return recorded;
            next = page.Next;
        }
        while (next is not null);
    }

    sealed record BatchIndex(Guid[] CharacterIds, EventSequenceNumber Sequence);
}

internal sealed record BatchHeader(ImportBatch Batch, AccountAlias Alias, EventSequenceNumber Sequence);
