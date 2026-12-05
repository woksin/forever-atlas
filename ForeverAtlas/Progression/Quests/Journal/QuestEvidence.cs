namespace ForeverAtlas.Progression.Quests.Journal;

/// <summary>
/// How a quest counts for eligibility. An observation wins over a manual mark; a disagreement is reported, not hidden.
/// </summary>
public enum QuestEvidence
{
    Unknown,
    ObservedComplete,
    ObservedActive,
    ObservedNotComplete,
    ManualComplete
}
