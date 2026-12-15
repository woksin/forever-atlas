using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Reputation.ObservationHistory;

namespace ForeverAtlas.Recap.Gains;

/// <summary>
/// One figure as last observed on or before each of two dates. A null observation time means nothing was observed
/// on or before that date, so the figure is "not observed" and no change is reported. Zero is never substituted.
/// </summary>
public record ObservedChange(DateTimeOffset? FromAt, long? From, DateTimeOffset? ToAt, long? To, long? Change);

public record DatedFigure(DateTimeOffset At, long Value);

/// <summary>A faction as last observed on or before each date; a null standing means not observed on that date.</summary>
public record FactionGain(
    int FactionId, ReputationStanding? FromStanding, int? FromValue, ReputationStanding? ToStanding, int? ToValue, long? Change);

/// <summary>Reputation as of each date. Factions that did not change between two observations are left out.</summary>
public record ReputationGains(DateTimeOffset? FromAt, DateTimeOffset? ToAt, FactionGain[] Factions);

/// <summary>Skill for one profession as observed on each date.</summary>
public record ProfessionGain(string Name, ObservedChange Skill);

public enum ObservedCollectionKind
{
    Mounts,
    Companions,
    Titles,
    Toys
}

/// <summary>The number of IDs reported by the observing character, not an ownership total.</summary>
public record CollectionGain(ObservedCollectionKind Kind, ObservedChange Count);

/// <summary>The "as observed on or before the date" comparison. Pure: the caller chooses the two instants.</summary>
internal static class GainsComparison
{
    internal static ObservedChange Compare(IEnumerable<DatedFigure> points, DateTimeOffset fromEnd, DateTimeOffset toEnd)
    {
        var observations = points.ToArray();
        var from = LatestAtOrBefore(observations, point => point.At, fromEnd);
        var to = LatestAtOrBefore(observations, point => point.At, toEnd);
        return new(from?.At, from?.Value, to?.At, to?.Value, from is not null && to is not null ? to.Value - from.Value : null);
    }

    internal static ProfessionGain[] CompareProfessions(ProfessionObservationHistory[] histories, DateTimeOffset fromEnd, DateTimeOffset toEnd)
    {
        // Prefer a direct skill-line reading to a skill-window report at the same instant.
        var snapshots = histories.SelectMany(history => history.SkillLines).Concat(histories.SelectMany(history => history.Skills));
        return [.. snapshots.Where(snapshot => snapshot.At <= toEnd)
            .SelectMany(snapshot => snapshot.Skills.Select(skill => (snapshot.At, Skill: skill)))
            .GroupBy(point => point.Skill.Key).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new ProfessionGain(group.OrderByDescending(point => point.At).First().Skill.Name,
                Compare(group.Select(point => new DatedFigure(point.At, point.Skill.Skill)), fromEnd, toEnd)))];
    }

    internal static CollectionGain[] CompareCollections(CollectionObservationHistory[] histories, DateTimeOffset fromEnd, DateTimeOffset toEnd) =>
    [
        .. new[]
        {
            Collection(ObservedCollectionKind.Mounts, histories.SelectMany(history => history.Mounts), fromEnd, toEnd),
            Collection(ObservedCollectionKind.Companions, histories.SelectMany(history => history.Companions), fromEnd, toEnd),
            Collection(ObservedCollectionKind.Titles, histories.SelectMany(history => history.Titles), fromEnd, toEnd),
            Collection(ObservedCollectionKind.Toys, histories.SelectMany(history => history.Toys), fromEnd, toEnd),
        }.Where(row => row.Count.ToAt is not null)
    ];

    static CollectionGain Collection(ObservedCollectionKind kind, IEnumerable<CollectionCountSnapshot> snapshots, DateTimeOffset fromEnd, DateTimeOffset toEnd) =>
        new(kind, Compare(snapshots.Where(snapshot => snapshot.Count is not null).Select(snapshot => new DatedFigure(snapshot.At, snapshot.Count!.Value)), fromEnd, toEnd));

    internal static ReputationGains CompareReputation(IEnumerable<ReputationSnapshot> snapshots, DateTimeOffset fromEnd, DateTimeOffset toEnd)
    {
        // A snapshot without factions carries no usable standing (unknown completeness), so it is not an observation.
        var usable = snapshots.Where(snapshot => snapshot.Factions.Length > 0).ToArray();
        var from = LatestAtOrBefore(usable, snapshot => snapshot.At, fromEnd);
        var to = LatestAtOrBefore(usable, snapshot => snapshot.At, toEnd);
        if (from is null && to is null) return new(null, null, []);

        var spans = new Dictionary<int, IReadOnlyDictionary<ReputationStanding, int>>();
        IReadOnlyDictionary<ReputationStanding, int> SpansOf(int faction) => spans.TryGetValue(faction, out var found)
            ? found : spans[faction] = StandingEvidence.ObservedSpans(usable, new(faction));
        var start = from?.Factions.GroupBy(row => row.FactionId).ToDictionary(group => group.Key, group => group.First()) ?? [];
        var end = to?.Factions.GroupBy(row => row.FactionId).ToDictionary(group => group.Key, group => group.First()) ?? [];
        var factions = start.Keys.Union(end.Keys).Order().Select(id => Faction(id, start.GetValueOrDefault(id), end.GetValueOrDefault(id), SpansOf))
            .Where(row => row.Change != 0 || row.FromStanding != row.ToStanding).ToArray();
        return new(from?.At, to?.At, factions);
    }

    static FactionGain Faction(int id, ObservedFaction? from, ObservedFaction? to,
        Func<int, IReadOnlyDictionary<ReputationStanding, int>> spans)
    {
        long? change = from is { Value: not null, Max: > 0 } && to is { Value: not null, Max: > 0 }
            ? StandingEvidence.Gain(from, to, spans(id)) : null;
        return new(id, from?.Standing, from?.Value, to?.Standing, to?.Value, change);
    }

    static T? LatestAtOrBefore<T>(IEnumerable<T> items, Func<T, DateTimeOffset> at, DateTimeOffset end) where T : class =>
        items.Where(item => at(item) <= end).OrderByDescending(at).FirstOrDefault();
}
