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
            AdviceNotes.TrainTitle(skill.NextRank!, skill.Name), "SECONDARY_SKILL_NEAR_RANK_CAP",
            AdviceNotes.TrainWhy(skill),
            FormattableString.Invariant($"{skill.Skill}:{skill.MaxSkill}:{skill.RecordedAt?.UtcTicks}"), 5, AdvisorConfidence.Inferred)
        {
            CharacterId = skill.CharacterId,
            CharacterName = skill.CharacterName,
            Prerequisites = [new(AdviceNotes.TrainingRequired(skill.NextRank), PrerequisiteStates.Unknown, AdviceNotes.TrainingVerifyRequirements())],
            ProgressPoints = 1,
            GoldUnknownReason = AdviceNotes.TrainReturn(),
            Risk = 0,
            RiskReason = AdviceNotes.TrainRisk(),
            Evidence =
            [
                new("Professions", fixture ? FactTypes.Fixture : skill.Source == ProfessionState.Manual ? FactTypes.Manual : FactTypes.Observed,
                    AdviceNotes.TrainingReportedSkill(skill), skill.RecordedAt, fixture),
                new("Rank caps", FactTypes.Inferred, AdviceNotes.TrainingRankCaps(), null, false)
            ],
            Assumptions =
            [
                AdviceNotes.TrainingRulesAssumption(),
                AdviceNotes.TrainingMarginAssumption(),
                AdviceNotes.FixedMinutes()
            ],
            Link = "/professions"
        };
}
