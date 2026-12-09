using System.Reactive.Linq;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import.Diff;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Sources;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Conflicts;

/// <summary>Disagreements at the time of one import, not a comparison of the character's current displayed values.</summary>
[ReadModel]
public record ImportBatchConflicts(bool Available, bool FutureDated, ImportSectionConflict[] Conflicts)
{
    public static ISubject<ImportBatchConflicts> ImportConflictsForBatch(
        WorkspaceId workspaceId, BatchKey batchKey, IReadModels rm, IEventLog log, IEventTypes eventTypes)
    {
        var history = new BatchObservations(log, eventTypes);
        var reader = new ConflictHistory(history, eventTypes);
        return Observable.CombineLatest(
                rm.Observe<ImportBatch>(batch => batch.WorkspaceId == workspaceId),
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
                (batches, roster, workspaces) => Observable.FromAsync(token => reader.Read(
                    workspaces.SingleOrDefault(), batchKey, batches.ToArray(), roster.ToArray(), token)))
            .Switch()
            .AsLiveQuery();
    }
}

public record ImportSectionConflict(
    CharacterId CharacterId, CharacterName Name, ImportDiffSection Section,
    ConflictObservation Prior, ConflictObservation Incoming, bool KeptIncoming, ImportMergeReason Reason, bool CanReviewOtherSource);

public record ConflictObservation(
    DateTimeOffset? ObservedAt, DateTimeOffset? ExportedAt, DateTimeOffset ReceivedAt, long? Generation, SourceName ExportSource,
    string? SectionSource, string? ExportDevice, SectionCompleteness Completeness, bool? ViaConnector, bool FutureDated);

public enum ImportMergeReason
{
    NewerObservation,
    DatedObservation,
    MoreCompleteAtSameTime,
    SameSourceUndatedRefresh,
    ExistingObservationOnTie,
    ExistingMoreComplete,
    ExistingUndatedSource,
    LaterAppendOnTie
}

internal sealed class ConflictHistory(BatchObservations history, IEventTypes eventTypes)
{
    public async Task<ImportBatchConflicts> Read(WorkspaceContents? workspace, BatchKey batchKey,
        ImportBatch[] batches, CharacterDetail[] roster, CancellationToken token)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false }) return new(false, false, []);
        var selected = batches.SingleOrDefault(batch => batch.BatchKey == batchKey && !batch.IsDemo);
        if (selected is null || await history.Header(selected, token) is not { } header) return new(false, false, []);

        var (streams, until) = await history.StreamsFor(workspace, header, roster, token);
        var owned = roster.Where(character => !character.IsDemo).ToDictionary(character => character.Id.Value);
        var futureDated = ConflictSample.ExportedAt(selected) > selected.ImportedAt;
        if (!HasOwnedStreams(streams, owned, selected)) return new(false, futureDated, []);
        var imports = batches.Where(batch => !batch.IsDemo).ToDictionary(batch => batch.Id);
        var scope = new ReplayScope(selected, imports, until, ConflictSample.EventTypes.Select(eventTypes.GetEventTypeFor).ToArray());
        var conflicts = new List<ImportSectionConflict>();
        foreach (var chunk in streams.Distinct().Chunk(8))
        {
            var results = await Task.WhenAll(chunk.Select(id => Replay(owned[id], scope, token)));
            foreach (var result in results)
            {
                futureDated |= result.FutureDated;
                conflicts.AddRange(result.Conflicts);
            }
        }

        return new(true, futureDated, [.. conflicts.OrderBy(row => row.Name.Value, StringComparer.Ordinal)
            .ThenBy(row => row.CharacterId.Value).ThenBy(row => row.Section)]);
    }

    static bool HasOwnedStreams(Guid[] streams, Dictionary<Guid, CharacterDetail> owned, ImportBatch selected) =>
        (streams.Length > 0 || selected.CharacterCount == 0) && streams.All(owned.ContainsKey);

    async Task<ConflictReplay> Replay(CharacterDetail character, ReplayScope scope, CancellationToken token)
    {
        var replay = new ConflictReplay(character, scope.Selected, scope.Imports);
        var filter = new EventSequenceFilter(character.Id, EventTypes: scope.Types);
        await foreach (var recorded in history.ReadPages(null, scope.Until, filter, token))
        {
            replay.Apply(recorded.Content);
        }

        return replay;
    }

    sealed record ReplayScope(ImportBatch Selected, IReadOnlyDictionary<ImportBatchId, ImportBatch> Imports, EventSequenceNumber? Until, EventType[] Types);
}

// Replay only the automatic, whole-section merge on the stream that actually received the import.
// Source pins affect the displayed candidate, not the first (automatic) candidate used by the merge rule.
internal sealed class ConflictReplay(CharacterDetail character, ImportBatch selected, IReadOnlyDictionary<ImportBatchId, ImportBatch> imports)
{
    readonly Dictionary<ImportDiffSection, ConflictSample> _kept = [];
    readonly List<ImportSectionConflict> _conflicts = [];
    readonly Lazy<SectionSourceComparison[]> _sources = new(() => [.. SectionSourceComparison.For(character)]);
    bool _created;

    public bool FutureDated { get; private set; }
    public IEnumerable<ImportSectionConflict> Conflicts => _conflicts;

    public void Apply(object content)
    {
        if (content is CharacterObserved observed)
        {
            ObserveCharacter(observed);
            return;
        }

        if (!_created || ConflictSample.From(content) is not { } incoming) return;

        var prior = _kept.GetValueOrDefault(incoming.Section);
        var replace = incoming.Replaces(prior);
        if (replace) _kept[incoming.Section] = incoming;
        if (incoming.BatchId != selected.Id) return;

        CompareSelected(incoming, prior, replace);
    }

    void ObserveCharacter(CharacterObserved observed)
    {
        if (observed.WorkspaceId != character.WorkspaceId || observed.IsDemo) return;

        _created = true;
        if (observed.ImportBatchId == selected.Id) FutureDated |= observed.ObservedAt > selected.ImportedAt;
    }

    void CompareSelected(ConflictSample incoming, ConflictSample? prior, bool replace)
    {
        var incomingEvidence = incoming.Evidence(selected);
        FutureDated |= incomingEvidence.FutureDated;
        if (prior is null || prior.BatchId == incoming.BatchId) return;
        if (!imports.TryGetValue(prior.BatchId, out var priorBatch) || !incoming.DisagreesWith(prior)) return;

        var other = replace ? prior : incoming;
        var kept = replace ? incoming : prior;
        _conflicts.Add(new(character.Id, character.Name, incoming.Section,
            prior.Evidence(priorBatch), incomingEvidence, replace, incoming.ReasonAgainst(prior, replace), CanReview(other, kept)));
    }

    bool CanReview(ConflictSample other, ConflictSample kept) =>
        character.RetiredAt is null && other.Source is { } source && source != kept.Source && PinSectionSourceValidator.IsSourceName(source) &&
        other.PinnableSection is { } section && _sources.Value
            .Any(row => row.Section == section && row.Candidates.Any(candidate => candidate.Source == source));
}
