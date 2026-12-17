using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Reputation.ObservationHistory;

/// <summary>One unambiguous faction standing recorded in a snapshot.</summary>
public record ReputationRankReading(int FactionId, ReputationStanding Standing)
{
    internal static ReputationRankReading? From(IGrouping<int, ObservedFaction> observations)
    {
        var ranks = observations.Select(row => row.Standing).Distinct().Take(2).ToArray();
        return ranks.Length == 1 && ranks[0] is >= ReputationStanding.Hated and <= ReputationStanding.Exalted ? new(observations.Key, ranks[0]) : null;
    }
}
