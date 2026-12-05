namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// <see cref="SectionMerge"/> plus one rule for inventory containers: an undated observation may replace an undated
/// current observation when both name the same, known source, so a newer import from a source that never dates its
/// data (Syndicator) refreshes what its earlier import filled. Undated never replaces dated, dated rules are unchanged,
/// and observations from different or unknown sources are never exchanged by this rule.
/// </summary>
public static class SectionProvenanceMerge
{
    public static bool ShouldReplace(
        SectionCompleteness? currentCompleteness,
        DateTimeOffset? currentObservedAt,
        string? currentSource,
        SectionCompleteness incomingCompleteness,
        DateTimeOffset? incomingObservedAt,
        string? incomingSource) =>
        SectionMerge.ShouldReplace(currentCompleteness, currentObservedAt, incomingCompleteness, incomingObservedAt) ||
        IsUndatedRefreshFromSameSource(currentCompleteness, currentObservedAt, currentSource, incomingCompleteness, incomingObservedAt, incomingSource);

    static bool IsUndatedRefreshFromSameSource(
        SectionCompleteness? currentCompleteness,
        DateTimeOffset? currentObservedAt,
        string? currentSource,
        SectionCompleteness incomingCompleteness,
        DateTimeOffset? incomingObservedAt,
        string? incomingSource) =>
        currentCompleteness is not null && currentObservedAt is null && incomingObservedAt is null &&
        incomingCompleteness != SectionCompleteness.Unknown &&
        !string.IsNullOrEmpty(incomingSource) && incomingSource == currentSource;
}
