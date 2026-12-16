namespace ForeverAtlas.Recap.Screenshots.Indexing;

public sealed record ScreenshotFile(string Name, DateTimeOffset ModifiedAt);

/// <summary>Only bounded names and timestamps from the client screenshot directory.</summary>
public sealed record ScreenshotListingReport(ScreenshotFile[] Files, int Skipped)
{
    public const int MaximumFiles = 2000;
    public const int MaximumNameLength = 255;

    static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".tga", ".png" };

    internal static bool ValidName(string? name) => name is { Length: > 0 and <= MaximumNameLength } &&
        name.AsSpan().IndexOfAny('/', '\\', ':') < 0 && !name.Any(char.IsControl) &&
        ImageExtensions.Contains(Path.GetExtension(name));

    internal bool IsValid() => Skipped >= 0 && Files is { Length: <= MaximumFiles } &&
        Files.All(file => file is not null && ValidName(file.Name)) &&
        Files.DistinctBy(file => file.Name, StringComparer.Ordinal).Count() == Files.Length;

    internal bool SameAs(ScreenshotListingReport? other) => other is not null && Skipped == other.Skipped && Files.SequenceEqual(other.Files);
}
