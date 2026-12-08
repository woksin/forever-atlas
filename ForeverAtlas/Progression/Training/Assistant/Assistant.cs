using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Training.Assistant;

/// <summary>What retained trainer listings say, not a spellbook or a complete trainer catalog.</summary>
[ReadModel]
public record TrainingAssistant(
    int? Level, bool IsDemo, TrainingBudget Budget, TrainerListing[] Services, long? TrainingCostCopper,
    bool? TrainingCovered, TrainingRequirementLevel? NextTrainingLevel)
{
    public static ISubject<IEnumerable<TrainingAssistant>> TrainingAssistantForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        Observable.CombineLatest(
            LinkedObservations.Observe(workspaceId, models).Select(rows => rows.Where(row => row.Id == characterId)),
            CharacterTrainerVisits.ObserveFor(workspaceId, characterId, models),
            (characters, visits) => ForCharacter(characters.FirstOrDefault(), visits.FirstOrDefault()?.Evidence))
        .AsLiveQuery();

    static IEnumerable<TrainingAssistant> ForCharacter(CharacterDetail? character, ExportedTrainerVisits? evidence) =>
        character is null ? [] : [From(character, evidence)];

    internal static TrainingAssistant From(CharacterDetail character, ExportedTrainerVisits? evidence)
    {
        var level = character.Level is > 0 ? character.Level : null;
        var budget = TrainingBudget.From(character);
        var services = Listings(evidence, level, budget);
        var training = services.Where(row => !row.IsRiding).ToArray();
        var total = Subtotal(training, level);
        var nextLevel = training.Where(row => (row.State is "available" or "unavailable") && row.RequiredLevel > level)
            .Select(row => row.RequiredLevel).Min();
        return new(level, character.IsDemo, budget, services, total, budget.Covers(total), nextLevel is { } required ? new(required) : null);
    }

    static long? Subtotal(TrainerListing[] training, int? level)
    {
        if (level is null || training.Length == 0) return null;
        var possible = training.Where(row => (row.State is null or "available") && !(row.RequiredLevel > level)).ToArray();
        return possible.All(row => row.CanTrainNow == true && row.CostCopper.HasValue)
            ? possible.Sum(row => row.CostCopper.GetValueOrDefault()) : null;
    }

    static TrainerListing[] Listings(ExportedTrainerVisits? evidence, int? level, TrainingBudget budget) =>
        [.. (evidence?.Visits ?? [])
            .SelectMany(visit => visit.Services.Select(service => (visit.At, Service: service)))
            .GroupBy(row => (row.Service.Name, row.Service.Rank))
            .OrderBy(group => group.Key.Name, StringComparer.Ordinal).ThenBy(group => group.Key.Rank, StringComparer.Ordinal)
            .Select(group =>
            {
                var latest = group.Max(row => row.At);
                return TrainerListing.From(group.Where(row => row.At == latest).Select(row => row.Service).ToArray(),
                    latest, level, budget);
            })];
}

/// <summary>Wallet only; assets, unclaimed mail and other characters' gold are not spendable here.</summary>
public record TrainingBudget(long? WalletCopper, long? ReserveCopper, long? SpendableCopper, DateTimeOffset? ObservedAt)
{
    internal static TrainingBudget From(CharacterDetail character)
    {
        var currency = character.Currency;
        var wallet = currency is { Completeness: SectionCompleteness.Complete, ObservedAt: not null, Copper.Value: >= 0 }
            ? currency.Copper.Value : (long?)null;
        var reserve = character.GoldReserveCopper;
        return new(wallet, reserve, wallet is { } held ? Math.Max(0, held - reserve.GetValueOrDefault()) : null,
            wallet is not null ? currency?.ObservedAt : null);
    }

    internal bool? Covers(long? cost) => cost is { } price && SpendableCopper is { } spare ? spare >= price : null;
}

public record TrainerListing(string Name, string? Rank, string? State, int? RequiredLevel, long? CostCopper,
    DateTimeOffset ObservedAt, bool IsRiding, bool? CanTrainNow, bool? Covered)
{
    // These are exact client labels only, not a riding skill catalog. Other/localized labels stay unclassified.
    static readonly HashSet<string> _ridingLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Riding", "Apprentice Riding", "Journeyman Riding",
        "Horse Riding", "Wolf Riding", "Ram Riding", "Tiger Riding", "Raptor Riding", "Kodo Riding",
        "Mechanostrider Piloting", "Undead Horsemanship"
    };

    internal static TrainerListing From(TrainerService[] latest, DateTimeOffset at, int? level, TrainingBudget budget)
    {
        var first = latest[0];
        var state = latest.All(row => row.State == first.State) ? first.State : null;
        var required = latest.All(row => row.RequiredLevel == first.RequiredLevel) ? first.RequiredLevel : null;
        var cost = latest.All(row => row.CostCopper == first.CostCopper) ? first.CostCopper : null;
        return new(first.Name, first.Rank, state, required, cost, at, _ridingLabels.Contains(first.Name),
            CanTrain(state, level, required), state == "known" ? null : budget.Covers(cost));
    }

    static bool? CanTrain(string? state, int? level, int? required) => state switch
    {
        "known" or "unavailable" => false,
        "available" when level is not null && required is not null => level >= required,
        _ => null
    };
}
