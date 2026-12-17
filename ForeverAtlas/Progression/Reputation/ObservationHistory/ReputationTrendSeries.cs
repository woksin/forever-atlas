namespace ForeverAtlas.Progression.Reputation.ObservationHistory;

internal static class ReputationTrendSeries
{
    internal static IEnumerable<ReputationTrend> From(IEnumerable<ReputationObservationHistory> histories) =>
        [.. histories.SelectMany(history => history.Snapshots).GroupBy(snapshot => snapshot.At)
            .OrderBy(snapshot => snapshot.Key).TakeLast(ReputationObservationHistory.MaximumSnapshots)
            .Select(snapshot => new ReputationTrend(snapshot.Key, [.. snapshot.SelectMany(row => row.Factions)
                .GroupBy(faction => faction.FactionId).Select(ReputationRankReading.From).OfType<ReputationRankReading>()]))];
}
