using System.Reactive.Linq;
using System.Runtime.CompilerServices;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.BuildMarkers;

/// <summary>Dated changes in the workspace's reported client probe, not verified patch dates.</summary>
[ReadModel]
public record WorkspaceBuildMarkers(WorkspaceId WorkspaceId, BuildMarker[] Markers)
{
    public static ISubject<WorkspaceBuildMarkers> BuildMarkersForWorkspace(
        WorkspaceId workspaceId, IReadModels models, IEventLog log, IEventTypes eventTypes, TimeProvider clock)
    {
        var history = new BuildProbeHistory(log, eventTypes, clock);
        return Observe(workspaceId, models, new WorkspaceBuildMarkers(workspaceId, []),
            (ids, token) => history.ReadChanges(workspaceId, ids, token));
    }

    internal static ISubject<T> Observe<T>(WorkspaceId workspaceId, IReadModels models, T empty, Func<CharacterId[], CancellationToken, Task<T>> read)
    {
        var activeRoster = models.Observe<CharacterDirectoryEntry>(character =>
                character.WorkspaceId == workspaceId && character.RetiredAt == null && !character.IsDemo)
            .Select(characters => characters.Select(character => character.Id).OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)));
        var imports = models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault() is { IsDeleted: false, IsDemo: false } workspace
                ? (int?)workspace.BatchIds.Length : null)
            .DistinctUntilChanged();
        return activeRoster.CombineLatest(imports, (ids, importCount) => importCount is null
                ? Observable.Return(empty)
                : Observable.FromAsync(token => read(ids, token)))
            .Switch()
            .AsLiveQuery();
    }
}

/// <summary>The newest dated client probe from the active observers, not an installed or live client version.</summary>
[ReadModel]
public record LatestClientProbe(WorkspaceId WorkspaceId, DateTimeOffset? ObservedAt, GameBuild? Build, int? InterfaceVersion)
{
    public static ISubject<LatestClientProbe> LatestClientProbeForWorkspace(
        WorkspaceId workspaceId, IReadModels models, IEventLog log, IEventTypes eventTypes, TimeProvider clock)
    {
        var history = new BuildProbeHistory(log, eventTypes, clock);
        return WorkspaceBuildMarkers.Observe(workspaceId, models, new LatestClientProbe(workspaceId, null, null, null),
            (ids, token) => history.ReadLatest(workspaceId, ids, token));
    }
}

public record BuildMarker(
    DateTimeOffset ObservedAt,
    double AgeSeconds,
    string? Build,
    int? InterfaceVersion,
    bool? SeasonActive,
    int? ActiveSeasonId,
    bool BuildChanged,
    bool InterfaceChanged,
    bool SeasonChanged);

// Reading only these two event types on active streams preserves earlier observations without a persisted timeline.
internal sealed class BuildProbeHistory(IEventLog log, IEventTypes eventTypes, TimeProvider clock)
{
    public async Task<WorkspaceBuildMarkers> ReadChanges(WorkspaceId workspaceId, CharacterId[] ids, CancellationToken cancellationToken)
    {
        var asOf = clock.GetUtcNow();
        var probes = await ReadProbes(workspaceId, ids, asOf, cancellationToken);
        return new(workspaceId, [.. probes.GroupBy(probe => probe.Scope)
            .SelectMany(group => BuildProbe.Changes(group, asOf)).Distinct().OrderBy(marker => marker.ObservedAt)]);
    }

    public async Task<LatestClientProbe> ReadLatest(WorkspaceId workspaceId, CharacterId[] ids, CancellationToken cancellationToken)
    {
        var probes = await ReadProbes(workspaceId, ids, clock.GetUtcNow(), cancellationToken);
        var latest = probes.Max(probe => (DateTimeOffset?)probe.At);
        if (latest is null) return new(workspaceId, null, null, null);
        var values = BuildProbeValues.Agreed([.. probes.Where(probe => probe.At == latest).Select(probe => probe.Values)]);
        return new(workspaceId, latest, values.Build is { } build ? new GameBuild(build) : null, values.InterfaceVersion);
    }

    async Task<List<BuildProbe>> ReadProbes(WorkspaceId workspaceId, CharacterId[] ids, DateTimeOffset asOf, CancellationToken cancellationToken)
    {
        var probes = new List<BuildProbe>();
        foreach (var chunk in ids.Chunk(8))
        {
            var recorded = await Task.WhenAll(chunk.Select(id => ReadStream(workspaceId, id, asOf, cancellationToken)));
            probes.AddRange(recorded.SelectMany(entries => entries));
        }

        return probes;
    }

    async Task<List<BuildProbe>> ReadStream(WorkspaceId workspaceId, CharacterId id, DateTimeOffset asOf, CancellationToken cancellationToken)
    {
        var probes = new List<BuildProbe>();
        CharacterObserved? owner = null;
        await foreach (var recorded in ReadPages(id, cancellationToken))
        {
            if (recorded.Content is CharacterObserved character)
            {
                owner = OwnsStream(character, workspaceId, id) ? character : null;
            }
            else if (recorded.Content is ClientBuildObserved fact && owner is { } source && BuildProbe.From(source, fact, asOf) is { } probe)
            {
                probes.Add(probe);
            }
        }

        return probes;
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

    // A linked alias can report on the kept stream. Do not promote its evidence to the active roster.
    static bool OwnsStream(CharacterObserved character, WorkspaceId workspaceId, CharacterId id) =>
        character.WorkspaceId == workspaceId && !character.IsDemo &&
        CharacterId.For(workspaceId, character.AccountAlias, character.SourceCharacterKey) == id;
}

internal record BuildProbe(DateTimeOffset At, (GameRegion Region, GameRuleset Ruleset, int? ProjectId) Scope, BuildProbeValues Values)
{
    public static BuildProbe? From(CharacterObserved source, ClientBuildObserved fact, DateTimeOffset asOf)
    {
        if (fact.ImportBatchId != source.ImportBatchId) return null;
        return fact.Snapshot is { Completeness: not SectionCompleteness.Unknown, ObservedAt: { } at } snapshot && at <= asOf
            ? new(at, (source.Region, source.Ruleset, snapshot.ProjectId), BuildProbeValues.From(snapshot)) : null;
    }

    public static IEnumerable<BuildMarker> Changes(IEnumerable<BuildProbe> probes, DateTimeOffset asOf)
    {
        var previous = new BuildProbeValues(null, null, null, null);
        foreach (var reports in probes.GroupBy(probe => probe.At).OrderBy(group => group.Key))
        {
            var current = BuildProbeValues.Agreed([.. reports.Select(probe => probe.Values)]);
            if (current.ChangeFrom(previous, reports.Key, asOf) is { } marker) yield return marker;
            previous = current.WithBaseline(previous);
        }
    }
}

internal record BuildProbeValues(string? Build, int? InterfaceVersion, bool? SeasonActive, int? ActiveSeasonId)
{
    public static BuildProbeValues From(ExportedClientBuild snapshot) => new(
        string.IsNullOrWhiteSpace(snapshot.Build) ? null : snapshot.Build, snapshot.TocVersion, snapshot.SeasonActive, snapshot.ActiveSeasonId);

    public static BuildProbeValues Agreed(BuildProbeValues[] reports) => new(
        AgreedValue(reports.Select(report => report.Build)), AgreedValue(reports.Select(report => report.InterfaceVersion)),
        AgreedValue(reports.Select(report => report.SeasonActive)), AgreedValue(reports.Select(report => report.ActiveSeasonId)));

    public BuildMarker? ChangeFrom(BuildProbeValues earlier, DateTimeOffset at, DateTimeOffset asOf)
    {
        var buildChanged = Changed(earlier.Build, Build);
        var interfaceChanged = Changed(earlier.InterfaceVersion, InterfaceVersion);
        var seasonChanged = Changed(earlier.SeasonActive, SeasonActive) || Changed(earlier.ActiveSeasonId, ActiveSeasonId);
        return buildChanged || interfaceChanged || seasonChanged
            ? new(at, (asOf - at).TotalSeconds, Build, InterfaceVersion, SeasonActive, ActiveSeasonId, buildChanged, interfaceChanged, seasonChanged)
            : null;
    }

    // Missing or contradictory reports cannot establish a change; a later known value can still be compared.
    public BuildProbeValues WithBaseline(BuildProbeValues earlier) => new(
        Build ?? earlier.Build, InterfaceVersion ?? earlier.InterfaceVersion, SeasonActive ?? earlier.SeasonActive, ActiveSeasonId ?? earlier.ActiveSeasonId);

    static bool Changed<T>(T previous, T current) => previous is not null && current is not null &&
        !EqualityComparer<T>.Default.Equals(previous, current);

    static T? AgreedValue<T>(IEnumerable<T?> values)
    {
        var known = values.Where(value => value is not null).Distinct().Take(2).ToArray();
        return known.Length == 1 ? known[0] : default;
    }
}
