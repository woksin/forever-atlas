using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Gold.Feasibility;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Training.Assistant;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling.Investment;

/// <summary>Affordability scenarios, not claims about future earnings or gold returned by a purchase.</summary>
[ReadModel]
public record LevelingInvestment(
    bool IsDemo, TrainingBudget Budget, long? LowNetCopperPerDay, long? HighNetCopperPerDay, InvestmentOption[] Options)
{
    public static ISubject<IEnumerable<LevelingInvestment>> LevelingInvestmentForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, int horizonDays, IReadModels models, TimeProvider clock) =>
        models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.Id == characterId && row.RetiredAt == null)
            .Select(rows => ObserveFor(rows.FirstOrDefault(), horizonDays, models, clock))
            .Switch().AsLiveQuery();

    static IObservable<IEnumerable<LevelingInvestment>> ObserveFor(CharacterDetail? character, int horizonDays, IReadModels models, TimeProvider clock)
    {
        if (character is not { Level: > 0 and < LevelingEta.ForeverLevelCap } || horizonDays is < 1 or > 30)
            return Observable.Return<IEnumerable<LevelingInvestment>>([]);

        var workspaceId = character.WorkspaceId;
        var characterId = character.Id;
        var ledger = LedgerStatement.ObserveWorkspace(workspaceId, models, (entries, sessions, trades, links, mail, journalator) =>
            LedgerMath.Lines(entries, sessions, trades, links, mail, journalator)
                .Where(line => line.CharacterId == characterId && LedgerMath.IsCounted(line)).ToArray());
        var bags = models.Observe<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId && row.Id == characterId)
            .Select(rows => InvestmentBags.Observe(character, rows.FirstOrDefault()?.Bags, models, clock)).Switch();
        return Observable.CombineLatest(
            models.Observe<CharacterTrainerVisits>(row => row.WorkspaceId == workspaceId && row.Id == characterId),
            ledger, InvestmentGear.Observe(character, models, clock), bags,
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (visits, lines, gear, bagOptions, _) => Build(character, visits.FirstOrDefault()?.Evidence, lines, gear, bagOptions, horizonDays, clock.GetUtcNow()));
    }

    static IEnumerable<LevelingInvestment> Build(CharacterDetail character, ExportedTrainerVisits? evidence, LedgerLine[] lines,
        IEnumerable<InvestmentCandidate> gear, IEnumerable<InvestmentCandidate> bags, int horizonDays, DateTimeOffset now)
    {
        var training = TrainingAssistant.From(character, evidence);
        var pace = GoldFeasibilityMath.LedgerPace(character.Id, lines, now);
        var budget = InvestmentEvidence.IsRecent(training.Budget.ObservedAt, now)
            ? training.Budget : training.Budget with { SpendableCopper = null };
        var options = training.Services.Where(row => row.State != "known")
            .Select(row => new InvestmentCandidate(row.IsRiding ? "riding" : "training", row.Name, row.Rank, null,
                row.CostCopper, InvestmentEvidence.IsRecent(row.ObservedAt, now) ? row.CanTrainNow : null, "trainer", row.ObservedAt))
            .Concat(gear).Concat(bags)
            .Select(candidate => InvestmentOption.From(candidate, budget, pace.LowCopperPerDay, horizonDays));
        return [new(character.IsDemo, budget, pace.LowCopperPerDay, pace.HighCopperPerDay, [.. options])];
    }
}

public record InvestmentOption(string Kind, string? Name, string? Rank, int? ItemId, long? CostCopper,
    string Evidence, DateTimeOffset? ObservedAt, decimal? Benefit, bool? Covered, decimal? ReplaceDays, string Verdict)
{
    internal static InvestmentOption From(InvestmentCandidate candidate, TrainingBudget budget, long? lowPace, int horizonDays)
    {
        var cost = candidate.CostCopper;
        var covered = budget.Covers(cost);
        decimal? days = cost == 0 ? 0 : cost is { } amount && lowPace is > 0 ? Math.Ceiling((decimal)amount / lowPace.Value) : null;
        return new(candidate.Kind, candidate.Name, candidate.Rank, candidate.ItemId, cost,
            candidate.Evidence, candidate.ObservedAt, candidate.Benefit, covered, days, VerdictFor(candidate, covered, days, horizonDays));
    }

    static string VerdictFor(InvestmentCandidate candidate, bool? covered, decimal? days, int horizonDays) =>
        candidate.Evidence == "ownedGear" ? "useOwned" : (candidate.Eligible, covered, days) switch
        {
            (false, _, _) => "notReady",
            (null, _, _) => "unknown",
            (true, false, _) => "save",
            (true, true, { } replacementDays) when replacementDays <= horizonDays => "consider",
            (true, true, not null) => "costly",
            _ => "unknown"
        };
}

sealed record InvestmentCandidate(string Kind, string? Name, string? Rank, int? ItemId, long? CostCopper,
    bool? Eligible, string Evidence, DateTimeOffset? ObservedAt = null, decimal? Benefit = null);

static class InvestmentEvidence
{
    internal static bool IsRecent(DateTimeOffset? observedAt, DateTimeOffset now) =>
        observedAt <= now && observedAt >= now.AddDays(-StalenessLimits.CharacterSectionDays);
}
