using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Pace;

/// <summary>Calendar-time profession pace derived from retained readings. No pace is inferred from mixed import sources.</summary>
[ReadModel]
public record SkillPace(CharacterId CharacterId, bool HasMixedSources, IReadOnlyList<ProfessionSkillPace> Professions)
{
    public static ISubject<IEnumerable<SkillPace>> SkillPaceForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            rm.Observe<ProfessionObservationHistory>(history => history.WorkspaceId == workspaceId),
            rm.Observe<GoalTree>(tree => tree.Id == workspaceId && !tree.IsDeleted),
            (roster, histories, trees) => SkillPaceCalculation.Build(roster, histories, trees.SelectMany(tree => tree.Goals)))
        .AsLiveQuery();
}

internal static class SkillPaceCalculation
{
    internal static IEnumerable<SkillPace> Build(IEnumerable<CharacterDetail> roster, IEnumerable<ProfessionObservationHistory> histories,
        IEnumerable<AccountGoal> goals)
    {
        var characters = roster.ToArray();
        var aliases = characters.Where(character => character.LinkedInto is not null).ToLookup(character => character.LinkedInto!);
        var historyByCharacter = histories.ToLookup(history => history.Id);
        var goalsByOwner = goals.Where(goal => goal.MarkedDoneAt is null && goal.Target.Measure == GoalMeasure.ProfessionSkill)
            .SelectMany(goal => goal.Owners.Select(owner => (Owner: owner, goal.Target))).ToLookup(entry => entry.Owner, entry => entry.Target);
        return [.. characters.Where(character => character.RetiredAt is null).Select(character =>
        {
            var linked = aliases[character.Id].OrderBy(alias => alias.Id.Value).ToArray();
            var members = linked.Prepend(character).ToArray();
            var mixed = members.SelectMany(member => member.CandidateSources().Professions)
                .Select(section => section.Source ?? string.Empty).Distinct(StringComparer.Ordinal).Skip(1).Any();
            return mixed
                ? new SkillPace(character.Id, true, [])
                : new SkillPace(character.Id, false, Paces(LinkedObservations.Combine(character, linked),
                    members.SelectMany(member => historyByCharacter[member.Id]).ToArray(), goalsByOwner[character.Id]));
        })];
    }

    static ProfessionSkillPace[] Paces(CharacterDetail character, ProfessionObservationHistory[] histories, IEnumerable<GoalTarget> goals)
    {
        // Like Recap Gains, prefer a direct skill-line reading to a skill-window report at the same instant.
        var snapshots = histories.SelectMany(history => history.SkillLines).Concat(histories.SelectMany(history => history.Skills)).ToArray();
        var dates = snapshots.Select(snapshot => snapshot.At).Distinct().Order().TakeLast(MaximumChartReadings).ToArray();
        var byProfession = snapshots.SelectMany(snapshot => snapshot.Skills.Select(skill => (snapshot.At, skill.Skill, Key: ObservationKey(skill.Key))))
            .ToLookup(point => point.Key, point => (point.At, point.Skill), StringComparer.Ordinal);
        var byGoal = goals.ToLookup(goal => ObservationKey(goal.ProfessionKey), goal => goal.Amount, StringComparer.Ordinal);
        var current = character.ProfessionSkillLines is { } lines
            ? lines.Lines.Select(line => (Key: ProfessionKeys.ForRecipeCatalog(line.Key), Max: (int?)line.MaxSkill))
            : (character.Professions?.Skills ?? []).Select(skill => (Key: ProfessionKeys.ForRecipeCatalog(skill.ProfessionKey), Max: skill.MaxSkill));
        return [.. current.DistinctBy(skill => skill.Key).Select(skill =>
        {
            var key = ObservationKey(skill.Key);
            var ordered = OrderReadings(byProfession[key]);
            return CalculateOrdered(new(skill.Key), ordered, skill.Max, byGoal[key]) with { Readings = ChartReadings(ordered, dates) };
        })];
    }

    const int MaximumChartReadings = 200;

    internal static ProfessionSkillPace Calculate(ProfessionKey profession, IEnumerable<(DateTimeOffset At, int Skill)> readings,
        int? observedCap, IEnumerable<long?>? openGoalTargets = null) =>
        CalculateOrdered(profession, OrderReadings(readings), observedCap, openGoalTargets);

    static (DateTimeOffset At, int Skill)[] OrderReadings(IEnumerable<(DateTimeOffset At, int Skill)> readings) =>
        [.. readings.OrderBy(reading => reading.At).DistinctBy(reading => reading.At)];

    static ProfessionSkillPace CalculateOrdered(ProfessionKey profession, (DateTimeOffset At, int Skill)[] ordered,
        int? observedCap, IEnumerable<long?>? openGoalTargets)
    {
        var window = ReadingsSinceLastDrop(ordered);
        if (window.Length < 2 || window[^1].Skill == window[0].Skill) return new(profession, null, 0, window.Length, null, null, null);

        var latest = window[^1];
        var nextGoal = openGoalTargets?.Where(amount => amount > latest.Skill && amount <= int.MaxValue).Min();
        var target = (int?)nextGoal ?? observedCap;
        // Count time spent at the same rank, including any flat tail, instead of measuring only the days with gains.
        var changes = window.DistinctBy(reading => reading.Skill).SkipLast(1).Append(latest).ToArray();
        var daysPerPoint = changes.Zip(changes.Skip(1), (from, to) => (to.At - from.At).TotalDays / (to.Skill - from.Skill)).Order().ToArray();
        var median = (daysPerPoint[(daysPerPoint.Length - 1) / 2] + daysPerPoint[daysPerPoint.Length / 2]) / 2;
        var (earliest, latestDate) = target is { } targetSkill && targetSkill > latest.Skill
            ? ReachDates(latest.At, targetSkill - latest.Skill, daysPerPoint[0], daysPerPoint[^1])
            : (null, null);
        return new(profession, 1 / median, (latest.At - window[0].At).TotalDays, window.Length, target, earliest, latestDate);
    }

    static SkillReading[] ChartReadings((DateTimeOffset At, int Skill)[] ordered, DateTimeOffset[] dates)
    {
        var values = ordered.ToDictionary(reading => reading.At, reading => (int?)reading.Skill);
        return [.. dates.Select(at => new SkillReading(at, values.GetValueOrDefault(at)))];
    }

    static (DateTimeOffset At, int Skill)[] ReadingsSinceLastDrop((DateTimeOffset At, int Skill)[] ordered)
    {
        for (var index = ordered.Length - 1; index > 0; index--)
        {
            if (ordered[index].Skill < ordered[index - 1].Skill) return ordered[index..];
        }
        return ordered;
    }

    static (DateTimeOffset? Earliest, DateTimeOffset? Latest) ReachDates(DateTimeOffset at, int remaining, double fastest, double slowest)
    {
        // Round outward to UTC dates, from the last reading rather than from today.
        var utc = at.UtcDateTime;
        var earliest = Math.Floor(utc.TimeOfDay.TotalDays + remaining * fastest);
        var latest = Math.Ceiling(utc.TimeOfDay.TotalDays + remaining * slowest);
        if (latest > (DateTime.MaxValue.Date - utc.Date).TotalDays) return (null, null);
        return (new DateTimeOffset(utc.Date.AddDays(earliest)), new DateTimeOffset(utc.Date.AddDays(latest)));
    }

    // The history stores names without the matrix's legacy: prefix.
    static string ObservationKey(string? key)
    {
        const string legacyPrefix = "legacy:";
        var normalized = ProfessionKeys.Normalize(key);
        return normalized.StartsWith(legacyPrefix, StringComparison.Ordinal) ? normalized[legacyPrefix.Length..].Trim() : normalized;
    }
}

/// <summary>The pace and optional target dates for one observed profession.</summary>
public record ProfessionSkillPace(
    ProfessionKey ProfessionKey, double? PointsPerDay, double Days, int ReadingCount,
    int? Target, DateTimeOffset? Earliest, DateTimeOffset? Latest)
{
    public SkillReading[] Readings { get; init; } = [];
}
