using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Instances.Observing;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Recap.Gains;

namespace ForeverAtlas.Recap.Chapter;

internal sealed class ChapterProgress(ChapterSpan span, CharacterDetail[] roster,
    IEnumerable<CharacterPlayedTime> played, IEnumerable<CharacterJourney> journeys,
    IEnumerable<ProfessionObservationHistory> professions, IEnumerable<ReputationObservationHistory> reputation,
    IEnumerable<CharacterInstanceEntries> instances)
{
    readonly ILookup<CharacterId, CharacterDetail> _aliases = roster.Where(row => row.LinkedInto is not null).ToLookup(row => row.LinkedInto!);
    readonly ILookup<CharacterId, CharacterPlayedTime> _played = played.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, CharacterJourney> _journeys = journeys.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, ProfessionObservationHistory> _professions = professions.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, ReputationObservationHistory> _reputation = reputation.ToLookup(row => row.Id);
    readonly ILookup<CharacterId, CharacterInstanceEntries> _instances = instances.ToLookup(row => row.Id);

    // Retired characters are still part of a historical recap. Only aliases are folded into the character kept.
    IEnumerable<CharacterDetail> Characters => roster.Where(row => row.LinkedInto is null).OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase);

    IEnumerable<CharacterId> Members(CharacterDetail character) => _aliases[character.Id].Select(row => row.Id).Prepend(character.Id);

    internal (ChapterCoverage, ChapterLevels[]) Levels()
    {
        var dates = new List<DateTimeOffset>();
        var rows = new List<ChapterLevels>();
        foreach (var character in Characters)
        {
            var members = Members(character).ToArray();
            var snapshots = members.SelectMany(id => _played[id]).SelectMany(history => history.Snapshots)
                .Where(point => point.Level is not null && span.Includes(point.At)).ToArray();
            var moments = members.SelectMany(id => _journeys[id]).SelectMany(history => history.Moments)
                .Where(moment => moment.Kind == JourneyMomentKind.LevelReached && moment.Number is > 0 && span.Includes(moment.OccurredAt)).ToArray();
            dates.AddRange(snapshots.Select(point => point.At));
            dates.AddRange(moments.Select(point => point.OccurredAt));
            if (snapshots.Length == 0 && moments.Length == 0) continue;
            rows.Add(new(character.Id.Value, character.Name.Value, ReachedLevels(snapshots, moments)));
        }
        return (span.Coverage(dates), [.. rows]);
    }

    internal static int[] ReachedLevels(ObservedProgressSnapshot[] snapshots, IEnumerable<JourneyMoment> moments)
    {
        var readings = snapshots.GroupBy(point => point.At).OrderBy(group => group.Key)
            .Select(group => group.Select(point => point.Level!.Value).Distinct().Take(2).ToArray())
            .Where(levels => levels.Length == 1).Select(levels => levels[0]).ToArray();
        var betweenReadings = readings.Zip(readings.Skip(1))
            .Where(pair => pair.Second > pair.First).SelectMany(pair => Enumerable.Range(pair.First + 1, pair.Second - pair.First));
        return [.. snapshots.Where(point => point.Reason == ProgressSnapshotReason.LevelUp).Select(point => point.Level!.Value)
            .Union(moments.Select(moment => moment.Number!.Value)).Union(betweenReadings).Order()];
    }

    internal (ChapterCoverage, ChapterProfession[]) Professions()
    {
        var dates = new List<DateTimeOffset>();
        var rows = new List<ChapterProfession>();
        foreach (var character in Characters)
        {
            var histories = Members(character).SelectMany(id => _professions[id]).ToArray();
            // Direct skill-line readings take priority over skill-window readings at the same instant, as in Gains.
            var snapshots = histories.SelectMany(row => row.SkillLines).Concat(histories.SelectMany(row => row.Skills))
                .Where(snapshot => snapshot.Skills.Length > 0 && span.Includes(snapshot.At)).ToArray();
            dates.AddRange(snapshots.Select(snapshot => snapshot.At));
            foreach (var skill in snapshots.SelectMany(snapshot => snapshot.Skills.Select(row => (snapshot.At, Row: row)))
                .GroupBy(point => point.Row.Key).OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                var ordered = skill.DistinctBy(point => point.At).OrderBy(point => point.At).ToArray();
                var first = ordered[0];
                var last = ordered[^1];
                long? gain = first.At == last.At ? null : (long)last.Row.Skill - first.Row.Skill;
                if (gain is null or > 0) rows.Add(new(character.Id.Value, character.Name.Value, last.Row.Name, gain));
            }
        }
        return (span.Coverage(dates), [.. rows]);
    }

    internal (ChapterCoverage, ChapterReputation[]) Reputation()
    {
        var dates = new List<DateTimeOffset>();
        var rows = new List<ChapterReputation>();
        foreach (var character in Characters)
        {
            var snapshots = Members(character).SelectMany(id => _reputation[id]).SelectMany(row => row.Snapshots)
                .Where(snapshot => snapshot.Factions.Length > 0 && span.Includes(snapshot.At)).ToArray();
            dates.AddRange(snapshots.Select(snapshot => snapshot.At));
            rows.AddRange(FactionMovements(character, snapshots));
        }
        return (span.Coverage(dates), [.. rows]);
    }

    static IEnumerable<ChapterReputation> FactionMovements(CharacterDetail character, ReputationSnapshot[] snapshots)
    {
        var factions = snapshots.SelectMany(snapshot => snapshot.Factions.Select(row => (snapshot.At, Row: row)))
            .GroupBy(point => point.Row.FactionId).OrderBy(group => group.Key);
        foreach (var faction in factions)
        {
            var observations = faction.GroupBy(point => point.At).OrderBy(group => group.Key)
                .Select(group => group.Select(point => point.Row).Distinct().Take(2).ToArray())
                .Where(rows => rows.Length == 1).Select(rows => rows[0]).ToArray();
            if (observations.Length == 0) continue;
            var from = observations.Length > 1 ? observations[0] : null;
            var to = observations[^1];
            var points = ReputationPoints(from, to, snapshots);
            if (points != 0 || from?.Standing != to.Standing)
                yield return new(character.Id.Value, character.Name.Value, faction.Key, FixtureCatalog.Faction(new FactionKey(faction.Key))?.Name,
                    from?.Standing, to.Standing, points);
        }
    }

    static long? ReputationPoints(ObservedFaction? from, ObservedFaction to, ReputationSnapshot[] snapshots) =>
        from is { Value: not null, Max: > 0 } && to is { Value: not null, Max: > 0 }
            ? StandingEvidence.Gain(from, to, StandingEvidence.ObservedSpans(snapshots, new FactionKey(to.FactionId))) : null;

    internal (ChapterCoverage, ChapterInstance[]) Instances()
    {
        var entries = Characters.SelectMany(InstanceEntries).Where(entry => span.Includes(entry.At)).ToArray();
        var rows = entries.GroupBy(entry => (entry.Name, entry.Raid)).OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ChapterInstance(group.Key.Name, group.Key.Raid, group.Count())).ToArray();
        return (span.Coverage(entries.Select(entry => entry.At)), rows);
    }

    IEnumerable<(DateTimeOffset At, string? Name, bool? Raid)> InstanceEntries(CharacterDetail character)
    {
        var entryLogs = Members(character).SelectMany(id => _instances[id]).SelectMany(row => row.Histories).SelectMany(history => history.Entries)
            .Select(entry => (entry.RecordId, At: entry.EntryInstant(), entry.Name, entry.Raid));
        // Both Atlas observers use the same entry id. The recap can outlive its entry log but cannot classify it.
        var recaps = _aliases[character.Id].Prepend(character).SelectMany(row => row.InstanceRecaps?.Rows ?? [])
            .Select(run => (RecordId: run.Id, At: run.EnteredAt, run.Name, Raid: (bool?)null));
        return entryLogs.Concat(recaps).GroupBy(entry => (entry.RecordId, entry.At)).Select(group =>
            (group.Key.At, group.Select(entry => entry.Name).FirstOrDefault(name => name is not null),
                group.Select(entry => entry.Raid).FirstOrDefault(raid => raid is not null)));
    }
}
