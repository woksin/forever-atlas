using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Progression.Leveling.Investment;
using ForeverAtlas.Progression.Training.Assistant;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Ranking;

internal static class ProgressionProtection
{
    internal static async Task<long?> Read(WorkspaceId workspace, bool isDemo, DateTimeOffset asOf, IReadModels models)
    {
        if (await models.GetInstanceById<GoalTree>(workspace.Value) is not { IsDeleted: false } tree) return null;

        // Gold goals, saved production shopping and reagent restock already flow through GoldCommitment.
        var goals = tree.Goals
            .Where(goal => goal.MarkedDoneAt is null && (goal.Deadline is null || goal.Deadline <= asOf.AddHours(RiskGates.DefaultHorizonHours)))
            .Where(goal => goal.Target.Measure is not (GoalMeasure.Gold or GoalMeasure.SubGoals)).ToArray();
        if (goals.Length == 0) return 0;
        if (goals.Any(goal => goal.Target is not { Measure: GoalMeasure.Level, Amount: > 0 } || goal.Owners.Length == 0)) return null;

        var targets = goals.SelectMany(goal => goal.Owners.Select(owner => (Owner: owner, Level: goal.Target.Amount!.Value)))
            .GroupBy(target => target.Owner).ToDictionary(group => group.Key, group => group.Max(target => target.Level));
        var characters = (await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace && row.RetiredAt == null))
            .Where(row => row.IsDemo == isDemo).ToDictionary(row => row.Id);
        var visits = (await models.Current<CharacterTrainerVisits>(row => row.WorkspaceId == workspace)).ToDictionary(row => row.Id);
        decimal total = 0;
        foreach (var (owner, level) in targets)
        {
            if (!characters.TryGetValue(owner, out var character) || character.Level is not > 0) return null;
            if (character.Level >= level) continue;
            if (!visits.TryGetValue(owner, out var visit)) return null;
            if (TrainerCost(character, visit.Evidence, level, asOf) is not { } cost) return null;
            total += cost;
        }
        return total <= long.MaxValue ? (long)total : null;
    }

    static decimal? TrainerCost(CharacterDetail character, ExportedTrainerVisits evidence, int level, DateTimeOffset asOf)
    {
        // Keep unresolved requirements in the set: they could apply and cannot establish a known cost.
        var services = TrainingAssistant.From(character, evidence).Services
            .Where(row => row.State != "known" && !(row.RequiredLevel > level)).ToArray();
        if (services.Length == 0) return null;
        decimal total = 0;
        foreach (var service in services)
        {
            if (!InvestmentEvidence.IsRecent(service.ObservedAt, asOf)) return null;
            if (service is not { State: not null, RequiredLevel: > 0, CostCopper: >= 0 and var cost }) return null;
            total += cost;
        }
        return total;
    }
}
