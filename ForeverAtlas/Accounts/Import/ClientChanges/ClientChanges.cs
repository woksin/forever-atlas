using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.ClientChanges;

/// <summary>A dated loss of realm reporting, or a withheld comparison if FirstAffectedAt is unknown.</summary>
public record ClientChangeNotice(CharacterId CharacterId, string Name, DateTimeOffset LatestObservationAt,
    DateTimeOffset? LastGoodAt, DateTimeOffset? FirstAffectedAt);

/// <summary>Workspace-local client change notices; derived from the original captures, not the merged roster.</summary>
[ReadModel]
public record WorkspaceClientChanges(WorkspaceId WorkspaceId, ClientChangeNotice[] Notices)
{
    public static ISubject<WorkspaceClientChanges> ClientChangesForWorkspace(
        WorkspaceId workspaceId, IReadModels models, IEventLog log, IEventTypes eventTypes, TimeProvider clock)
    {
        var activeRoster = models.Observe<CharacterDirectoryEntry>(character =>
                character.WorkspaceId == workspaceId && character.RetiredAt == null && !character.IsDemo)
            .Select(characters => characters.Select(character => character.Id).OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)));
        var imports = ImportBatch.ImportHistory(workspaceId, models)
            .Select(batches => batches.Where(batch => !batch.IsDemo && batch.SourceName.Value == "forever-atlas-addon")
                .ToDictionary(batch => batch.Id));
        var history = new RealmCaptureHistory(log, eventTypes);
        return activeRoster.CombineLatest(imports, (ids, batches) => Observable.FromAsync(async token =>
                new WorkspaceClientChanges(workspaceId, await history.Read(workspaceId, ids, batches, clock.GetUtcNow(), token))))
            .Switch().AsLiveQuery();
    }
}

internal sealed class RealmCaptureHistory(IEventLog log, IEventTypes eventTypes)
{
    public async Task<ClientChangeNotice[]> Read(WorkspaceId workspaceId, CharacterId[] ids,
        IReadOnlyDictionary<ImportBatchId, ImportBatch> batches, DateTimeOffset asOf, CancellationToken cancellationToken)
    {
        if (batches.Count == 0) return [];
        var notices = new List<ClientChangeNotice>();
        foreach (var chunk in ids.Chunk(8))
        {
            var found = await Task.WhenAll(chunk.Select(id => ReadObserver(workspaceId, id, batches, asOf, cancellationToken)));
            notices.AddRange(found.OfType<ClientChangeNotice>());
        }
        return [.. notices.OrderByDescending(notice => notice.FirstAffectedAt ?? notice.LatestObservationAt)
            .ThenBy(notice => notice.CharacterId.Value)];
    }

    async Task<ClientChangeNotice?> ReadObserver(WorkspaceId workspaceId, CharacterId id,
        IReadOnlyDictionary<ImportBatchId, ImportBatch> batches, DateTimeOffset asOf, CancellationToken cancellationToken)
    {
        var captures = new List<RealmCapture>();
        CharacterObserved? owner = null;
        ExportedClientBuild? probe = null;
        await foreach (var recorded in ReadPages(id, cancellationToken))
        {
            if (recorded.Content is CharacterObserved character)
            {
                AddCapture(captures, owner, probe, batches, asOf);
                // A linked-away alias can write to the kept character's stream. It is not the same observer.
                owner = OwnsStream(character, workspaceId, id) ? character : null;
                probe = null;
            }
            else if (recorded.Content is ClientBuildObserved build && build.ImportBatchId == owner?.ImportBatchId)
            {
                probe = build.Snapshot;
            }
        }
        AddCapture(captures, owner, probe, batches, asOf);
        return RealmCapture.FindNotice(id, captures);
    }

    static void AddCapture(List<RealmCapture> captures, CharacterObserved? owner, ExportedClientBuild? probe,
        IReadOnlyDictionary<ImportBatchId, ImportBatch> batches, DateTimeOffset asOf)
    {
        if (owner is not null && batches.TryGetValue(owner.ImportBatchId, out var batch) &&
            RealmCapture.From(owner, probe, batch, asOf) is { } capture)
        {
            captures.Add(capture);
        }
    }

    async IAsyncEnumerable<AppendedEvent> ReadPages(CharacterId id, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var filter = new EventSequenceFilter(id, EventTypes:
            [eventTypes.GetEventTypeFor(typeof(CharacterObserved)), eventTypes.GetEventTypeFor(typeof(ClientBuildObserved))]);
        EventSequenceNumber? next = null;
        do
        {
            var page = await log.GetPage(EventSequencePageRequest.Forward(next, 128, filter), cancellationToken);
            foreach (var recorded in page.Events) yield return recorded;
            next = page.Next;
        }
        while (next is not null);
    }

    static bool OwnsStream(CharacterObserved character, WorkspaceId workspaceId, CharacterId id) =>
        character.WorkspaceId == workspaceId && !character.IsDemo &&
        CharacterId.For(workspaceId, character.AccountAlias, character.SourceCharacterKey) == id;
}

// Null means the capture cannot attest to realm presence; it is different from a usable probe lacking a realm.
internal sealed record RealmCapture(DateTimeOffset At, string Name, bool? RealmReported)
{
    public static RealmCapture? From(CharacterObserved character, ExportedClientBuild? probe, ImportBatch batch, DateTimeOffset asOf)
    {
        var latestValidAt = batch.ExportedAt < asOf ? batch.ExportedAt : asOf;
        if (probe is { Completeness: not SectionCompleteness.Unknown, ObservedAt: { } at } && at <= latestValidAt)
        {
            // The dated clientBuild section has attempted the realm probe since its first version.
            return new(at, character.Name.Value, !string.IsNullOrWhiteSpace(probe.Realm));
        }

        // The client probe did not supply a usable capture. Only the character observation can date this unknown.
        return character.ObservedAt <= latestValidAt ? new(character.ObservedAt, character.Name.Value, null) : null;
    }

    public static ClientChangeNotice? FindNotice(CharacterId id, IEnumerable<RealmCapture> captures)
    {
        DateTimeOffset? lastGood = null;
        DateTimeOffset? firstAffected = null;
        RealmCapture? latest = null;
        foreach (var capture in captures.GroupBy(capture => capture.At).OrderBy(group => group.Key).Select(Agree))
        {
            latest = capture;
            if (latest.RealmReported == true)
            {
                lastGood = latest.At;
                firstAffected = null;
            }
            else if (latest.RealmReported == false && lastGood.HasValue)
            {
                firstAffected ??= latest.At;
            }
        }

        if (latest is null) return null;
        if (latest.RealmReported is null) return new(id, latest.Name, latest.At, lastGood, null);
        return firstAffected is { } since ? new(id, latest.Name, latest.At, lastGood, since) : null;
    }

    // Re-exporting a capture does not advance its date. Conflicting reports at the same instant are unknown.
    static RealmCapture Agree(IEnumerable<RealmCapture> reports)
    {
        var values = reports.Select(capture => capture.RealmReported).OfType<bool>().Distinct().ToArray();
        return reports.First() with { RealmReported = values.Length == 1 ? values[0] : null };
    }
}
