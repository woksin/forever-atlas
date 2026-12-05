namespace ForeverAtlas.Accounts.Import.Upload;

static class ForeverProgressionPreview
{
    internal static IEnumerable<ImportPreviewSection> SectionsOf(ExportedForeverProgression? progression)
    {
        if (progression?.LegacyPoints is { } points) yield return new("Legacy points", SectionCompleteness.Partial, points.ObservedAt);
        if (progression?.WellRested is { } rank) yield return new("Well Rested", SectionCompleteness.Partial, rank.ObservedAt);
        if (progression?.Challenges is { } challenges) yield return new("Legacy challenges", SectionCompleteness.Partial, challenges.ObservedAt);
        if (progression?.LibraryBooks is { } books) yield return new("Library books", SectionCompleteness.Partial, books.ObservedAt);
    }
}
