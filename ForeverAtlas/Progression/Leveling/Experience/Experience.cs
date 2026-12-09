using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.Experience;

/// <summary>Retained XP spans for a character. A reimport can extend a span or supply its end, but cannot erase it.</summary>
[ReadModel]
public record CharacterExperience(CharacterId Id, WorkspaceId WorkspaceId, DateTimeOffset ObservedAt, ObservedXpSpan[] Spans)
{
    public static CharacterExperience Reduce(XpGainsObserved observed, CharacterExperience? current, EventContext context)
    {
        var spans = (current?.Spans ?? []).Concat(observed.Spans).GroupBy(span => span.RecordId, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(span => span.EndedAt.HasValue).ThenByDescending(span => span.Gains.Length).First())
            .OrderBy(span => span.StartedAt).ThenBy(span => span.RecordId, StringComparer.Ordinal).TakeLast(ExportedXpGains.MaximumSpans);
        return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId,
            current is not null && current.ObservedAt > observed.ObservedAt ? current.ObservedAt : observed.ObservedAt, [.. spans]);
    }

    internal static CharacterExperience? Combine(CharacterId id, CharacterExperience[] rows) =>
        LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with
        {
            Id = id,
            Spans = [.. rows.SelectMany(row => row.Spans).GroupBy(span => span.RecordId, StringComparer.Ordinal)
                .Select(group => group.OrderByDescending(span => span.EndedAt.HasValue).ThenByDescending(span => span.Gains.Length).First())
                .OrderBy(span => span.StartedAt).ThenBy(span => span.RecordId, StringComparer.Ordinal)]
        } : null;

    public static CharacterExperience? Reduce(WorkspaceItemRemoved removed, CharacterExperience? current) => null;
    public static CharacterExperience? Reduce(CharacterRemovedWithWorkspace removed, CharacterExperience? current) => null;
}

public record XpHourlyRange(int SampleCount, double? MinimumPerHour, double? MaximumPerHour);

public record XpActivityRate(XpGainCause Cause, XpHourlyRange Range);

public record XpNextLevelEstimate(DateTimeOffset BarObservedAt, double MinimumSeconds, double MaximumSeconds, int SampleCount);

/// <summary>Per observed online hour of qualifying stretches, not hours spent killing or questing.</summary>
public record XpActivityPace(XpActivityRate[] Activities, DateTimeOffset LatestGainAt, XpNextLevelEstimate? NextLevel)
{
    const int MinimumSamples = 3;

    internal static XpActivityPace? From(CharacterExperience? experience, ObservedProgressSnapshot[] snapshots, int? level)
    {
        if (experience is null || experience.Spans.Length == 0) return null;
        var spans = experience.Spans;
        var samples = spans.Where(span => IsRateSample(span, spans)).ToArray();
        var lastGain = spans.Max(span => span.Gains.Max(gain => gain.At));
        var activities = Enum.GetValues<XpGainCause>().Select(cause => new XpActivityRate(cause,
            Range(samples, span => span.Gains.Sum(gain => AmountFor(gain, cause))))).ToArray();
        var total = Range(samples, span => span.Gains.Sum(gain => (long)gain.Xp));
        var bar = snapshots.Where(snapshot => IsUsableBar(snapshot, lastGain, level)).MaxBy(snapshot => snapshot.At);
        return new(activities, lastGain, Estimate(bar, total));
    }

    static bool IsRateSample(ObservedXpSpan span, ObservedXpSpan[] spans) => span.EndedAt.HasValue && !spans.Any(other =>
        other.RecordId != span.RecordId && other.StartedAt < span.EndedAt &&
        (other.EndedAt ?? other.Gains.Max(gain => gain.At)) > span.StartedAt);

    static bool IsUsableBar(ObservedProgressSnapshot snapshot, DateTimeOffset lastGain, int? level) =>
        level.HasValue && snapshot.At >= lastGain && snapshot.Level == level && snapshot.Xp is >= 0 && snapshot.XpMax > snapshot.Xp;

    static long AmountFor(ObservedXpGain gain, XpGainCause cause) => cause == XpGainCause.RestedBonus ? gain.RestedXp ?? 0 :
        cause == gain.Cause ? gain.Xp - (gain.RestedXp ?? 0) : 0;

    static XpHourlyRange Range(ObservedXpSpan[] spans, Func<ObservedXpSpan, long> amount)
    {
        var rates = spans.Select(span => amount(span) * 3600d / (span.EndedAt!.Value - span.StartedAt).TotalSeconds)
            .Where(rate => rate > 0).ToArray();
        return rates.Length < MinimumSamples ? new(rates.Length, null, null) : new(rates.Length, rates.Min(), rates.Max());
    }

    static XpNextLevelEstimate? Estimate(ObservedProgressSnapshot? bar, XpHourlyRange total) =>
        bar is { Xp: { } xp, XpMax: { } max } && total is { MinimumPerHour: { } minimum, MaximumPerHour: { } maximum }
            ? new(bar.At, (max - xp) * 3600d / maximum, (max - xp) * 3600d / minimum, total.SampleCount)
            : null;
}
