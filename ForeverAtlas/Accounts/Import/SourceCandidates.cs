namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Keeps the latest observation of one section per source, with the observation the merge rule chose first (ADR 0151).
/// The first entry is what a character shows when no source is pinned, so the default is the merge rule unchanged.
/// </summary>
public static class SourceCandidates
{
    /// <summary>More sources than any supported set of adapters names; a file cannot grow a character without bound.</summary>
    public const int MaximumSources = 8;

    /// <summary>
    /// Applies an observation. It moves first when the merge rule lets it replace the current choice; otherwise it
    /// only refreshes what its own source said before. The same array is returned when nothing changed.
    /// </summary>
    /// <typeparam name="T">The section's observation.</typeparam>
    /// <param name="candidates">The latest observation per source, the merge rule's choice first.</param>
    /// <param name="incoming">The new observation.</param>
    /// <param name="sourceOf">The source an observation names; null when it names none.</param>
    /// <param name="shouldReplace">The section's merge rule; the current observation is null when there is none.</param>
    /// <returns>The candidates after the observation.</returns>
    public static T[] Observe<T>(T[] candidates, T incoming, Func<T, string?> sourceOf, Func<T?, T, bool> shouldReplace)
        where T : class
    {
        var key = Key(sourceOf(incoming));
        var index = Array.FindIndex(candidates, candidate => Key(sourceOf(candidate)) == key);
        if (shouldReplace(candidates.FirstOrDefault(), incoming))
        {
            return [.. candidates.Where((_, at) => at != index).Prepend(incoming).Take(MaximumSources)];
        }

        // At index zero the source's own observation is the current choice, which the rule just kept.
        if (index == 0 || !shouldReplace(index < 0 ? null : candidates[index], incoming)) return candidates;
        return index < 0
            ? candidates.Length < MaximumSources ? [.. candidates, incoming] : candidates
            : [.. candidates.Select((candidate, at) => at == index ? incoming : candidate)];
    }

    /// <summary>
    /// The observation a character shows: the pinned source's when it has a usable one, otherwise the merge rule's choice.
    /// </summary>
    /// <typeparam name="T">The section's observation.</typeparam>
    /// <param name="candidates">The latest observation per source, the merge rule's choice first.</param>
    /// <param name="pinned">The pinned source, or null when none is pinned.</param>
    /// <param name="sourceOf">The source an observation names.</param>
    /// <param name="isUsable">Whether an observation holds a value; a pin never replaces a value with unknown.</param>
    /// <returns>The observation in use, or null when the section was never observed.</returns>
    public static T? Effective<T>(T[] candidates, string? pinned, Func<T, string?> sourceOf, Func<T, bool> isUsable)
        where T : class =>
        (string.IsNullOrEmpty(pinned) ? null : candidates.FirstOrDefault(candidate => sourceOf(candidate) == pinned && isUsable(candidate)))
            ?? candidates.FirstOrDefault();

    // Observations that name no source share one entry; they cannot be told apart and cannot be pinned.
    static string Key(string? source) => source ?? string.Empty;
}
