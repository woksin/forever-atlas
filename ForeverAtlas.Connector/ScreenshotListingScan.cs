using System.IO.Enumeration;
using ForeverAtlas.Recap.Screenshots.Indexing;

namespace ForeverAtlas.Connector;

/// <summary>Enumerates the approved client's screenshot folder without opening any of its files.</summary>
internal static class ScreenshotListingScan
{
    // The least useful item is dequeued first, so the retained set stays bounded regardless of folder size.
    static readonly Comparer<ScreenshotFile> ByRetention = Comparer<ScreenshotFile>.Create((left, right) =>
        left.ModifiedAt != right.ModifiedAt ? left.ModifiedAt.CompareTo(right.ModifiedAt) : StringComparer.Ordinal.Compare(right.Name, left.Name));

    internal static ScreenshotListingReport Read(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var directory = LocalFiles.Confined(settings.AddonsInstallPath(), "Screenshots");
        LocalFiles.VerifyNoLinks(directory, requireExisting: true);
        var entries = new FileSystemEnumerable<ScreenshotFile?>(directory, ReadEntry, new EnumerationOptions
        {
            AttributesToSkip = 0,
            IgnoreInaccessible = false
        });
        var retained = new PriorityQueue<ScreenshotFile, ScreenshotFile>(ByRetention);
        var skipped = 0;
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry is not null)
            {
                if (retained.Count < ScreenshotListingReport.MaximumFiles)
                {
                    retained.Enqueue(entry, entry);
                    continue;
                }
                retained.EnqueueDequeue(entry, entry);
            }
            skipped++;
        }
        LocalFiles.VerifyNoLinks(directory, requireExisting: true);
        return new([.. retained.UnorderedItems.Select(item => item.Element).OrderDescending(ByRetention)], skipped);
    }

    static ScreenshotFile? ReadEntry(ref FileSystemEntry entry)
    {
        if ((entry.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0 ||
            entry.FileName.Length > ScreenshotListingReport.MaximumNameLength) return null;
        var name = entry.FileName.ToString();
        return ScreenshotListingReport.ValidName(name) ? new(name, entry.LastWriteTimeUtc) : null;
    }
}
