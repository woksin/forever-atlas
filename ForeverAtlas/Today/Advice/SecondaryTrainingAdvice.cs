using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Secondary;
using ForeverAtlas.Professions.Secondary.Overview;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Advice;

/// <summary>
/// A hint to train the next rank of a secondary profession whose currently known skill is near its rank cap.
/// </summary>
internal static class SecondaryTrainingAdvice
{
    internal static async Task<ActivityCandidate[]> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, IReadModels models, bool isDemo)
    {
        if (snapshot.Characters.Count == 0) return [];
        var state = await ProfessionState.Load(workspaceId, snapshot, models);
        return [.. SecondarySkills.From(state)
            .Where(skill => skill is { NearCap: true, NextRank: not null, Knowledge: Knowledge.Known })
            .OrderBy(skill => skill.PointsToCap)
            .ThenBy(skill => skill.CharacterName, StringComparer.Ordinal).ThenBy(skill => skill.SkillKey, StringComparer.Ordinal)
            .Take(WorkspaceAdvice.MaxPerSource)
            .Select(skill => Candidate(skill, isDemo))];
    }

    static ActivityCandidate Candidate(SecondarySkill skill, bool fixture) =>
        new(
            $"professions:train-rank:{skill.CharacterId.Value:N}:{skill.SkillKey}", ActivityKinds.ProfessionTraining, "Professions",
            $"Train {skill.NextRank} {skill.Name}", "SECONDARY_SKILL_NEAR_RANK_CAP",
            $"{skill.Name} is {skill.Skill} of {skill.MaxSkill}, {skill.PointsToCap} from the {skill.Rank} cap. The next rank raises the cap to {skill.NextRankCap}.",
            FormattableString.Invariant($"{skill.Skill}:{skill.MaxSkill}:{skill.RecordedAt?.UtcTicks}"), 5, AdvisorConfidence.Inferred)
        {
            CharacterId = skill.CharacterId,
            CharacterName = skill.CharacterName,
            Prerequisites = [new($"Where and how {skill.NextRank} is learned", PrerequisiteStates.Unknown, "Trainer, cost, and level or skill requirements are not verified. Check in game.")],
            ProgressPoints = 1,
            GoldUnknownReason = "Training a rank has no gold return, and its cost is unknown.",
            Risk = 0,
            RiskReason = "A reminder to check a trainer, not a purchase.",
            Evidence =
            [
                new("Professions", fixture ? FactTypes.Fixture : skill.Source == ProfessionState.Manual ? FactTypes.Manual : FactTypes.Observed,
                    $"{skill.Name} {skill.Skill} / {skill.MaxSkill}, reported as \"{skill.ReportedKey}\".", skill.RecordedAt, fixture),
                new("Rank caps", FactTypes.Inferred, $"{string.Join(", ", SecondarySkillRules.Ranks.Select(rank => $"{rank.Name} {rank.Cap}"))}. {SecondarySkillRules.RuleLabel}.", null, false)
            ],
            Assumptions =
            [
                $"Rank caps follow the {SecondarySkillRules.RuleLabel.ToLowerInvariant()}.",
                $"Near the cap means within {SecondarySkillRules.NearCapMargin} points; that margin is this app's choice.",
                WorkspaceAdvice.TimeAssumption
            ],
            Link = "/professions"
        };
}
