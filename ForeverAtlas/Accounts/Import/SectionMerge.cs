namespace ForeverAtlas.Accounts.Import;

public static class SectionMerge
{
    public static bool ShouldReplace(
        SectionCompleteness? currentCompleteness,
        DateTimeOffset? currentObservedAt,
        SectionCompleteness incomingCompleteness,
        DateTimeOffset? incomingObservedAt)
    {
        if (currentCompleteness is null)
        {
            return true;
        }

        if (incomingCompleteness == SectionCompleteness.Unknown)
        {
            return currentCompleteness == SectionCompleteness.Unknown && incomingObservedAt != currentObservedAt;
        }

        if (currentCompleteness == SectionCompleteness.Unknown)
        {
            return true;
        }

        return Nullable.Compare(incomingObservedAt, currentObservedAt) > 0 ||
            (incomingObservedAt == currentObservedAt && incomingCompleteness == SectionCompleteness.Complete &&
                currentCompleteness == SectionCompleteness.Partial);
    }
}
