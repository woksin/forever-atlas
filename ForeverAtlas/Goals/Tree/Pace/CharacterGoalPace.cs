using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Pace;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Leveling.Eta;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;

namespace ForeverAtlas.Goals.Tree.Pace;

internal sealed record OwnerPace(
    double Remaining,
    double? Rate = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    GoalPaceReason Reason = GoalPaceReason.None)
{
    internal static OwnerPace Reached { get; } = new(0);

    internal static OwnerPace Unknown(GoalPaceReason reason) => new(0, Reason: reason);
}

internal sealed class CharacterGoalPace(GoalPaceEvidence evidence, DateTimeOffset now)
{
    readonly ILookup<CharacterId, CharacterPlayedTime> _played = evidence.Played.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, CharacterJourney> _journeys = evidence.History.Journeys.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, ReputationObservationHistory> _reputation = evidence.History.Reputation.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, ProfessionObservationHistory> _professions = evidence.Professions.ToLookup(row => row.Id);

    internal OwnerPace Estimate(AccountGoal goal, CharacterId owner) => goal.Target.Measure switch
    {
        GoalMeasure.Level => Level(owner, goal.Target.Amount),
        GoalMeasure.Reputation => Reputation(owner, goal.Target),
        GoalMeasure.ProfessionSkill => Profession(owner, goal),
        _ => OwnerPace.Unknown(GoalPaceReason.MissingObservation)
    };

    OwnerPace Level(CharacterId owner, long? target)
    {
        var character = evidence.Directory.FirstOrDefault(row => row.Id == owner);
        if (character is null || target is null) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        var members = LinkedObservations.Members(owner, evidence.Roster);
        var played = CharacterPlayedTime.Combine(owner, [.. members.SelectMany(member => _played[member])]);
        var journey = CharacterJourney.Combine(owner, [.. members.SelectMany(member => _journeys[member])]);
        var (eta, _) = LevelingEta.Evaluate(character, played, journey);
        if (eta.Level is not { } level) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        if (level >= target.Value) return OwnerPace.Reached;

        return eta.CalendarTime is { MinimumSeconds: { } minimum, MedianSeconds: { } median, MaximumSeconds: { } maximum }
            ? Project(target.Value - level, TimeSpan.SecondsPerDay / median, TimeSpan.SecondsPerDay / maximum, TimeSpan.SecondsPerDay / minimum)
            : OwnerPace.Unknown(GoalPaceReason.InsufficientHistory);
    }

    OwnerPace Reputation(CharacterId owner, GoalTarget target)
    {
        if (target is not { FactionId: { } factionId, Standing: { } standing }) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        if (!evidence.Directory.Any(row => row.Id == owner)) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        var faction = new FactionKey(factionId);
        var snapshots = ReputationSnapshots(owner);
        var readings = snapshots.Select(snapshot => (snapshot.At, Row: StandingEvidence.NumericStanding(snapshot, faction)))
            .Where(reading => reading.Row is not null).Select(reading => (reading.At, Row: reading.Row!)).ToArray();
        if (readings.Length == 0) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        var latest = readings[^1];
        if (latest.Row.Standing >= standing) return OwnerPace.Reached;

        var spans = StandingEvidence.ObservedSpans(snapshots, faction);
        if (StandingEvidence.ToThreshold(latest.Row, standing, spans) is not { } remaining)
            return OwnerPace.Unknown(GoalPaceReason.MissingStandingSpans);
        return ReputationProjection(readings, remaining, spans);
    }

    ReputationSnapshot[] ReputationSnapshots(CharacterId owner) => LinkedObservations.Members(owner, evidence.Roster)
        .SelectMany(member => _reputation[member]).SelectMany(history => history.Snapshots).Where(snapshot => snapshot.At <= now)
        .GroupBy(snapshot => snapshot.At)
        .Select(group => new ReputationSnapshot(group.Key, [.. group.SelectMany(snapshot => snapshot.Factions).Distinct()]))
        .OrderBy(snapshot => snapshot.At).ToArray();

    OwnerPace ReputationProjection((DateTimeOffset At, ObservedFaction Row)[] readings, long remaining, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        var recent = readings.Where(reading => reading.At >= now.AddDays(-30)).ToArray();
        if (recent.Length < 2) return OwnerPace.Unknown(GoalPaceReason.InsufficientHistory);
        var rates = recent.Zip(recent.Skip(1), (from, to) => StandingEvidence.Gain(from.Row, to.Row, spans) / (to.At - from.At).TotalDays).ToArray();
        if (rates.Any(rate => rate is null)) return OwnerPace.Unknown(GoalPaceReason.MissingStandingSpans);
        var gain = StandingEvidence.Gain(recent[0].Row, recent[^1].Row, spans);
        if (gain is not > 0) return OwnerPace.Unknown(GoalPaceReason.InsufficientHistory);

        var rate = gain.Value / (recent[^1].At - recent[0].At).TotalDays;
        return Project(remaining, rate, rates.Min()!.Value, rates.Max()!.Value);
    }

    OwnerPace Profession(CharacterId owner, AccountGoal goal)
    {
        var character = evidence.Roster.FirstOrDefault(row => row.Id == owner && row.RetiredAt is null);
        if (character is null || goal.Target.Amount is not { } amount) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        var aliases = evidence.Roster.Where(row => row.LinkedInto == owner).ToArray();
        var combined = LinkedObservations.Combine(character, aliases);
        var key = ProfessionKeys.ForRecipeCatalog(goal.Target.ProfessionKey ?? string.Empty);
        var skill = ObservedSkill(combined, key);
        if (skill is null) return OwnerPace.Unknown(GoalPaceReason.MissingObservation);
        if (skill >= amount) return OwnerPace.Reached;

        var members = aliases.Prepend(character).ToArray();
        // Supply just this goal so its own target is estimated, rather than the next skill target in the matrix.
        var pace = SkillPaceCalculation.Build(members, members.SelectMany(row => _professions[row.Id]), [goal]).Single();
        if (pace.HasMixedSources) return OwnerPace.Unknown(GoalPaceReason.MixedProfessionSources);
        var skillPace = pace.Professions.FirstOrDefault(profession => profession.ProfessionKey.Value == key);
        if (skillPace is not { PointsPerDay: { } rate, Earliest: { } from, Latest: { } to } || skillPace.Target != amount)
            return OwnerPace.Unknown(GoalPaceReason.InsufficientHistory);

        return new(amount - skill.Value, rate, from, to);
    }

    static int? ObservedSkill(CharacterDetail character, string key) => character.ProfessionSkillLines is { } lines
        ? lines.Lines.FirstOrDefault(line => ProfessionKeys.ForRecipeCatalog(line.Key) == key)?.Skill
        : character.Professions?.Skills.FirstOrDefault(entry => ProfessionKeys.ForRecipeCatalog(entry.ProfessionKey) == key)?.Skill;

    OwnerPace Project(long remaining, double rate, double low, double high) => new(remaining, rate,
        GoalPaceCalculation.Project(now, remaining, high), GoalPaceCalculation.Project(now, remaining, low));
}
