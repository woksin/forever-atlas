using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Reputation.ObservationHistory;

internal static class StandingEvidence
{
    internal static IReadOnlyDictionary<ReputationStanding, int> ObservedSpans(IEnumerable<ReputationSnapshot> snapshots, FactionKey faction) => snapshots
        .Select(snapshot => NumericStanding(snapshot, faction)).OfType<ObservedFaction>()
        .GroupBy(row => row.Standing)
        .Where(group => group.Select(row => row.Max).Distinct().Count() == 1)
        .ToDictionary(group => group.Key, group => group.First().Max!.Value);

    internal static ObservedFaction? NumericStanding(ReputationSnapshot snapshot, FactionKey faction)
    {
        var rows = snapshot.Factions.Where(row => row.FactionId == faction.Value).Take(2).ToArray();
        return rows.Length == 1 && rows[0] is { Value: >= 0, Max: > 0 } row &&
            row.Standing >= ReputationStanding.Hated && row.Standing <= ReputationStanding.Exalted && row.Value <= row.Max ? row : null;
    }

    internal static long? Gain(ObservedFaction start, ObservedFaction end, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        if (start.Standing == end.Standing) return start.Max == end.Max ? (long?)end.Value - start.Value : null;
        return start.Standing < end.Standing
            ? ToThreshold(start, end.Standing, spans) + end.Value
            : -(ToThreshold(end, start.Standing, spans) + start.Value);
    }

    internal static long? ToThreshold(ObservedFaction start, ReputationStanding target, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        var amount = (long)start.Max!.Value - start.Value!.Value;
        for (var rank = start.Standing + 1; rank < target; rank++)
        {
            if (!spans.TryGetValue(rank, out var span)) return null;
            amount += span;
        }
        return amount;
    }
}
