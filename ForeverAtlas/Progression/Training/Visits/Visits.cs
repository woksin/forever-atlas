using System.Reactive.Linq;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Training.Visits;

public record TrainerService(string Name, string? Rank, string? State, int? RequiredLevel, long? CostCopper)
{
    internal bool IsValid() => IsPlain(Name, 128) && (Rank is null || IsPlain(Rank, 64)) &&
        State is null or "available" or "unavailable" or "known" &&
        RequiredLevel is null or (> 0 and <= 255) && CostCopper is null or (>= 0 and <= int.MaxValue);

    internal static bool IsPlain(string? text, int limit) => !string.IsNullOrWhiteSpace(text) && text.Length <= limit &&
        !text.Any(character => char.IsControl(character) || character == '|');
}

public record TrainerVisit(string Trainer, DateTimeOffset At, int? ListedServices, TrainerService[] Services)
{
    internal bool IsValid(DateTimeOffset observedAt) => TrainerService.IsPlain(Trainer, 128) &&
        At > DateTimeOffset.UnixEpoch && At <= observedAt && Services is { Length: <= ExportedTrainerVisits.MaximumServices } &&
        (ListedServices is null || ListedServices >= Services.Length) && Services.All(service => service is not null && service.IsValid());
}

public record ExportedTrainerVisits(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    TrainerVisit[] Visits)
{
    public const int CurrentVersion = 1;
    public const int MaximumVisits = 8;
    public const int MaximumServices = 128;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Visits is { Length: > 0 and <= MaximumVisits } &&
        Visits.All(visit => visit is not null && visit.IsValid(ObservedAt)) &&
        Visits.Select(visit => visit.Trainer).Distinct(StringComparer.Ordinal).Count() == Visits.Length;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("trainer-visits-observed")]
public record TrainerVisitsObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedTrainerVisits Evidence);

[ReadModel]
public record CharacterTrainerVisits(CharacterId Id, WorkspaceId WorkspaceId, ExportedTrainerVisits Evidence)
{
    public static CharacterTrainerVisits Reduce(TrainerVisitsObserved observed, CharacterTrainerVisits? current, EventContext context)
    {
        var incoming = observed.Evidence;
        if (current is null) return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, incoming);

        // An older export can fill a different trainer, but cannot make a held listing older.
        var previous = current.Evidence;
        var (latest, older) = incoming.ObservedAt >= previous.ObservedAt ? (incoming, previous) : (previous, incoming);
        var visits = latest.Visits.Concat(older.Visits)
            .OrderByDescending(visit => visit.At).ThenBy(visit => visit.Trainer, StringComparer.Ordinal)
            .DistinctBy(visit => visit.Trainer, StringComparer.Ordinal).Take(ExportedTrainerVisits.MaximumVisits);
        return current with { Evidence = latest with { Visits = [.. visits] } };
    }

    internal static IObservable<IEnumerable<CharacterTrainerVisits>> ObserveFor(WorkspaceId workspace, CharacterId id, IReadModels models) =>
        LinkedObservations.ObserveFor(id, models,
            ids => models.Observe<CharacterTrainerVisits>(row => row.WorkspaceId == workspace && ids.Contains(row.Id)), row => row.Id,
            rows => LinkedObservations.Latest(rows, row => row.Evidence.ObservedAt) is { } latest ? latest with { Id = id } : null);

    public static CharacterTrainerVisits? Reduce(WorkspaceItemRemoved removed, CharacterTrainerVisits? current) => null;
    public static CharacterTrainerVisits? Reduce(CharacterRemovedWithWorkspace removed, CharacterTrainerVisits? current) => null;
}

[ReadModel]
public record TrainingVisitPlan(TrainingBill Bill, TrainerVisit[] Visits)
{
    public static ISubject<IEnumerable<TrainingVisitPlan>> TrainingVisitPlanForCharacter(WorkspaceId workspaceId, CharacterId characterId, TargetLevel targetLevel, IReadModels models) =>
        CharacterTrainerVisits.ObserveFor(workspaceId, characterId, models)
            .Select(rows => Compose(rows.FirstOrDefault()?.Evidence, targetLevel?.Value ?? 0)).AsLiveQuery();

    static IEnumerable<TrainingVisitPlan> Compose(ExportedTrainerVisits? evidence, int targetLevel) => targetLevel is > 0 and <= 255
        ? [new(TrainingBill.For(targetLevel, evidence), evidence?.Visits ?? [])] : [];
}

/// <summary>Scenarios from retained listings only, not bounds on the cost at unvisited trainers.</summary>
public record TrainingBill(int TargetLevel, long? LowCopper, long? HighCopper, DateTimeOffset? LastVisitAt)
{
    public static TrainingBill For(int targetLevel, ExportedTrainerVisits? evidence)
    {
        if (evidence?.Visits is not { Length: > 0 } visits) return new(targetLevel, null, null, null);
        var lastVisitAt = visits.Max(visit => visit.At);
        if (visits.All(visit => visit.Services.Length == 0)) return new(targetLevel, null, null, lastVisitAt);

        var low = visits.Max(visit => visit.Services
            .Where(service => service.State == "available" && service.RequiredLevel <= targetLevel && service.CostCopper is not null)
            .GroupBy(service => (service.Name, service.Rank)).Sum(group => group.Min(service => service.CostCopper!.Value)));
        var possible = visits.SelectMany(visit => visit.Services)
            .Where(service => service.State != "known" && (service.RequiredLevel is null || service.RequiredLevel <= targetLevel)).ToArray();
        long? high = visits.Any(visit => visit.ListedServices != visit.Services.Length) || possible.Any(service => service.RequiredLevel is null || service.CostCopper is null)
            ? null : possible.Sum(service => service.CostCopper.GetValueOrDefault());
        return new(targetLevel, low, high, lastVisitAt);
    }
}
