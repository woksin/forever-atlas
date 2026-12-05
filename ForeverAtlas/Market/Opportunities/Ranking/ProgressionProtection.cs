using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Progression.Leveling.Investment;
using ForeverAtlas.Progression.Training.Assistant;
using ForeverAtlas.Progression.Training.Visits;

namespace ForeverAtlas.Market.Opportunities.Ranking;

internal static class ProgressionProtection
{
    internal static async Task<long?> Read(PlayerContext player, IReadModels models)
    {
        var workspace = player.Workspace;
        var tree = await models.GetInstanceById<GoalTree>(workspace.Value);
        // Gold goals, saved production shopping and reagent restock already flow through GoldCommitment.
        var goals = (tree is { IsDeleted: false } ? tree.Goals : [])
            .Where(goal => goal.MarkedDoneAt is null && (goal.Deadline is null || goal.Deadline <= player.AsOf.AddHours(RiskGates.DefaultHorizonHours)))
            .Where(goal => goal.Target.Measure is not (GoalMeasure.Gold or GoalMeasure.SubGoals)).ToArray();
        if (goals.Length == 0) return 0;
        if (goals.Any(goal => goal.Target is not { Measure: GoalMeasure.Level, Amount: > 0 } || goal.Owners.Length == 0)) return null;

        var targets = goals.SelectMany(goal => goal.Owners.Select(owner => (Owner: owner, Level: goal.Target.Amount!.Value)))
            .GroupBy(target => target.Owner).ToDictionary(group => group.Key, group => group.Max(target => target.Level));
        var characters = (await models.Current<CharacterDetail>(row => row.WorkspaceId == workspace && row.RetiredAt == null))
            .Where(row => row.IsDemo == player.IsDemo).ToDictionary(row => row.Id);
        var visits = (await models.Current<CharacterTrainerVisits>(row => row.WorkspaceId == workspace)).ToDictionary(row => row.Id);
        decimal total = 0;
        foreach (var (owner, level) in targets)
        {
            if (!characters.TryGetValue(owner, out var character) || character.Level is not > 0) return null;
            if (character.Level >= level) continue;
            if (!visits.TryGetValue(owner, out var visit)) return null;
            var services = TrainingAssistant.From(character, visit.Evidence).Services;
            if (services.Length == 0) return null;
            foreach (var service in services.Where(row => row.State != "known" && !(row.RequiredLevel > level)))
            {
                if (!InvestmentEvidence.IsRecent(service.ObservedAt, player.AsOf) ||
                    service.State is null || service.RequiredLevel is null || service.CostCopper is not >= 0) return null;
                total += service.CostCopper.Value;
            }
        }
        return total <= long.MaxValue ? (long)total : null;
    }
}
