using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Bounded spans of recorded XP changes. An open or interrupted span has no end and cannot establish pace.</summary>
public record ExportedXpGains(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ObservedXpSpan[] Spans)
{
    public const int CurrentVersion = 1;
    public const int MaximumSpans = 8;
    public const int MaximumGainsPerSpan = 80;
    public const int MinimumSampleSeconds = 300;
    public const int MaximumSampleSeconds = 86400;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Spans is { Length: > 0 and <= MaximumSpans } &&
        Spans.All(span => span is not null && span.IsValid(ObservedAt)) &&
        Spans.Select(span => span.RecordId).Distinct(StringComparer.Ordinal).Count() == Spans.Length;
}

public record ObservedXpSpan(string RecordId, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, ObservedXpGain[] Gains)
{
    internal bool IsValid(DateTimeOffset observedAt) =>
        !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= 128 &&
        StartedAt > DateTimeOffset.UnixEpoch && StartedAt <= observedAt &&
        (EndedAt is null || EndedAt <= observedAt && (EndedAt.Value - StartedAt).TotalSeconds is
            >= ExportedXpGains.MinimumSampleSeconds and <= ExportedXpGains.MaximumSampleSeconds) &&
        Gains is { Length: > 0 and <= ExportedXpGains.MaximumGainsPerSpan } &&
        Gains.All(gain => gain is not null && gain.IsValid() && gain.At >= StartedAt && gain.At <= (EndedAt ?? observedAt));
}

public enum XpGainCause
{
    Other = 0,
    Kill = 1,
    Quest = 2,
    Exploration = 3,

    /// <summary>An explicit bonus portion, used only in the derived activity breakdown.</summary>
    RestedBonus = 4
}

/// <param name="RestedXp">When separately named by the client, a portion of Xp, not an additional gain.</param>
public record ObservedXpGain(
    DateTimeOffset At, int Xp,
    [property: JsonConverter(typeof(JsonStringEnumConverter<XpGainCause>))] XpGainCause Cause,
    int? RestedXp = null)
{
    internal bool IsValid() => Xp > 0 && Cause is XpGainCause.Kill or XpGainCause.Quest or XpGainCause.Exploration or XpGainCause.Other &&
        (RestedXp is null || Cause == XpGainCause.Kill && RestedXp is > 0 && RestedXp <= Xp);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("xp-gains-observed")]
public record XpGainsObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, DateTimeOffset ObservedAt, ObservedXpSpan[] Spans);
