using ForeverAtlas.Characters.Roster.Detail;
using System.Reactive.Linq;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Quests.Watching;

public record QuestWatch(int QuestId, string Label, string? Group)
{
    internal bool IsValid() => QuestId > 0 && IsPlain(Label, 96) && (Group is null || IsPlain(Group, 64));

    internal static bool IsPlain(string? text, int limit) => !string.IsNullOrWhiteSpace(text) && text.Length <= limit &&
        !text.Any(character => char.IsControl(character) || character == '|');
}

public record WatchedQuestReading(int QuestId, DateTimeOffset At, string? Name, bool? InLog, bool? Ready, bool? TurnedIn)
{
    internal bool IsValid() => QuestId > 0 && At > DateTimeOffset.UnixEpoch && (Name is null || QuestWatch.IsPlain(Name, 128));
}

public record ExportedWatchedQuests(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ConfiguredAt,
    int Revision,
    QuestWatch[] Watches,
    WatchedQuestReading[] Rows)
{
    public const int CurrentVersion = 1;
    public const int MaximumWatches = 64;

    internal bool IsValid()
    {
        if (Version != CurrentVersion || Completeness != SectionCompleteness.Partial || ConfiguredAt <= DateTimeOffset.UnixEpoch || Revision <= 0 ||
            Watches is not { Length: <= MaximumWatches } || Rows is not { Length: <= MaximumWatches } ||
            !Watches.All(watch => watch is not null && watch.IsValid())) return false;

        var ids = Watches.Select(watch => watch.QuestId).ToHashSet();
        return ids.Count == Watches.Length && Rows.All(row => row is not null && ids.Contains(row.QuestId) && row.IsValid()) &&
            Rows.Select(row => row.QuestId).Distinct().Count() == Rows.Length;
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("watched-quests-observed")]
public record WatchedQuestsObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedWatchedQuests Evidence);

[ReadModel]
public record CharacterWatchedQuests(CharacterId Id, WorkspaceId WorkspaceId, ExportedWatchedQuests Evidence)
{
    public static ISubject<IEnumerable<CharacterWatchedQuests>> WatchedQuestsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        LinkedObservations.ObserveInWorkspace(workspaceId, models,
            models.Observe<CharacterWatchedQuests>(row => row.WorkspaceId == workspaceId), row => row.Id,
            (id, rows) => LinkedObservations.Latest(rows, row => row.Evidence.ConfiguredAt) is { } latest ? latest with { Id = id } : null).AsLiveQuery();

    public static CharacterWatchedQuests Reduce(WatchedQuestsObserved observed, CharacterWatchedQuests? current, EventContext context)
    {
        var incoming = observed.Evidence;
        if (current is null) return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, incoming);

        var previous = current.Evidence;
        var config = (incoming.ConfiguredAt, incoming.Revision).CompareTo((previous.ConfiguredAt, previous.Revision)) > 0 ? incoming : previous;
        var watched = config.Watches.Select(watch => watch.QuestId).ToHashSet();
        var readings = incoming.Rows.Concat(previous.Rows).Where(row => watched.Contains(row.QuestId))
            .OrderByDescending(row => row.At).DistinctBy(row => row.QuestId).OrderBy(row => row.QuestId);
        return current with { Evidence = config with { Rows = [.. readings] } };
    }

    public static CharacterWatchedQuests? Reduce(WorkspaceItemRemoved removed, CharacterWatchedQuests? current) => null;
    public static CharacterWatchedQuests? Reduce(CharacterRemovedWithWorkspace removed, CharacterWatchedQuests? current) => null;
}
