using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Instances.Splits;

public record DungeonBossSplit(int Number, string? FromBoss, string ToBoss, double? Seconds, double? DeltaSeconds);

public record DungeonSplitRun(string Id, CharacterId CharacterId, CharacterName CharacterName, DateTimeOffset EnteredAt,
    int? ObservedDeaths, double? ClearSeconds, double? DeltaSeconds, bool IsBest, IReadOnlyList<DungeonBossSplit> BossSplits);

[ReadModel]
public record DungeonSplitGroup(string? Name, double? BestClearSeconds, double? MedianClearSeconds, IReadOnlyList<DungeonSplitRun> Runs)
{
    public static ISubject<IEnumerable<DungeonSplitGroup>> DungeonSplitsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            InstanceRecapCard.InstanceRecapsInWorkspace(workspaceId, models),
            models.Observe<RaidAttendanceEvidence>(row => row.WorkspaceId == workspaceId),
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted),
            (runs, attendance, workspaces) => workspaces.SingleOrDefault() is { } workspace
                ? DungeonSplits.Calculate(runs, attendance, workspace.IdentityRoutes)
                : [])
        .AsLiveQuery();
}

internal static class DungeonSplits
{
    internal static IEnumerable<DungeonSplitGroup> Calculate(IEnumerable<InstanceRecapCard> runs,
        IEnumerable<RaidAttendanceEvidence> attendance, IEnumerable<CharacterIdentityRoute>? routes = null)
    {
        // As in Raid Night Cost, only a raid entry for the same character, record id and entry instant matches a recap.
        var resolve = IdentityRoutes.Resolver(routes);
        var raids = attendance.SelectMany(row => row.Captures
            .Where(capture => capture is { Raid: not null, EntryRecordId: not null })
            .Select(capture => (resolve(row.Id), capture.EntryRecordId, capture.At))).ToHashSet();
        return runs.Where(card => !raids.Contains((card.CharacterId, card.Run.Id, card.Run.EnteredAt)))
            .GroupBy(card => string.IsNullOrWhiteSpace(card.Run.Name) ? null : card.Run.Name, StringComparer.Ordinal)
            .OrderBy(group => group.Key is null).ThenBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => Compare(group.Key, group)).ToArray();
    }

    static DungeonSplitGroup Compare(string? name, IEnumerable<InstanceRecapCard> cards)
    {
        var runs = cards.Select(card => new RunReading(card, name is not null && card.Run.ExitedAt is { } exit
            ? (exit - card.Run.EnteredAt).TotalSeconds : null))
            .OrderBy(run => run.ClearSeconds is null).ThenBy(run => run.ClearSeconds)
            .ThenByDescending(run => run.Card.Run.EnteredAt).ThenBy(run => run.Card.CharacterId.Value)
            .ThenBy(run => run.Card.Run.Id, StringComparer.Ordinal).ToArray();
        var clears = runs.Select(run => run.ClearSeconds).OfType<double>().ToArray();
        var best = runs[0];
        var baseline = best.ClearSeconds is not null
            ? Segments(best.Card.Run).ToDictionary(segment => segment.Key, segment => segment.Seconds)
            : [];
        double? median = clears.Length == 0 ? null : (clears[(clears.Length - 1) / 2] + clears[clears.Length / 2]) / 2;
        return new(name, best.ClearSeconds, median, [.. runs.Select(run => CompareRun(run, best, baseline))]);
    }

    static DungeonSplitRun CompareRun(RunReading run, RunReading best, IReadOnlyDictionary<SegmentKey, double?> baseline)
    {
        var (card, clear) = run;
        DungeonBossSplit[] splits = clear is null ? [] : [.. Segments(card.Run).Select((segment, index) =>
            new DungeonBossSplit(index + 1, segment.FromBoss, segment.ToBoss, segment.Seconds,
                segment.Seconds - baseline.GetValueOrDefault(segment.Key)))];
        return new(card.Run.Id, card.CharacterId, card.CharacterName, card.Run.EnteredAt, card.ObservedDeaths,
            clear, clear - best.ClearSeconds, clear is not null && ReferenceEquals(run, best), splits);
    }

    static IEnumerable<Segment> Segments(InstanceRecap run)
    {
        Attempt? previous = null;
        foreach (var attempt in Attempts(run.Encounters))
        {
            // A missing boundary must not turn two consecutive segments into one long split.
            var from = previous is null ? run.EnteredAt : previous.EndedAt;
            var seconds = from <= attempt.StartedAt ? (attempt.EndedAt - from)?.TotalSeconds : null;
            yield return new(new(previous?.Key, attempt.Key), previous?.Name, attempt.Name, seconds);
            previous = attempt;
        }
    }

    static IReadOnlyList<Attempt> Attempts(IEnumerable<RunEncounterObservation> observations)
    {
        var attempts = new List<Attempt>();
        var pending = new Dictionary<int, int>();
        var counts = new Dictionary<int, int>();
        foreach (var observation in observations.OrderBy(item => item.At))
        {
            var id = observation.EncounterId;
            var starts = observation.Phase == "start";
            if (!starts && pending.Remove(id, out var index))
            {
                attempts[index] = attempts[index] with { EndedAt = observation.At };
                continue;
            }

            if (starts) pending[id] = attempts.Count;
            var number = counts[id] = counts.GetValueOrDefault(id) + 1;
            attempts.Add(new(new(id, number), observation.Name, starts ? observation.At : null, null));
        }
        return attempts;
    }

    sealed record RunReading(InstanceRecapCard Card, double? ClearSeconds);

    readonly record struct EncounterKey(int Id, int Occurrence);

    readonly record struct SegmentKey(EncounterKey? From, EncounterKey To);

    sealed record Attempt(EncounterKey Key, string Name, DateTimeOffset? StartedAt, DateTimeOffset? EndedAt);

    sealed record Segment(SegmentKey Key, string? FromBoss, string ToBoss, double? Seconds);
}
