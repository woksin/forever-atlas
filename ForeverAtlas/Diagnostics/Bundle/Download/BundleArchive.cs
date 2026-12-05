using System.IO.Compression;
using System.Text;

namespace ForeverAtlas.Diagnostics.Bundle.Download;

/// <summary>Admits only known support entries and returns the exact manifest of the generated ZIP.</summary>
internal static class BundleArchive
{
    static readonly string[] _allowedFiles =
    [
        "app.json", "config.json", "recent-logs.txt", "addons.json", "observer-errors.json", "database-sizes.json", "crash-reports.json"
    ];

    internal static async Task<(byte[] Payload, string[] Files)> Create(IReadOnlyDictionary<string, string> sections, CancellationToken cancellationToken)
    {
        // Enforce the ZIP allowlist regardless of the input dictionary's comparer.
        var exactSections = new Dictionary<string, string>(sections, StringComparer.Ordinal);
        using var output = new MemoryStream();
        var files = new List<string>(_allowedFiles.Length);
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var name in _allowedFiles)
            {
                if (!exactSections.TryGetValue(name, out var text)) continue;
                using var entry = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
                await entry.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken);
                files.Add(name);
            }
        }
        return (output.ToArray(), files.ToArray());
    }
}
