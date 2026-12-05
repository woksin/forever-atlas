using System.Text;

namespace ForeverAtlas.Connector;

internal static class LocalFiles
{
    internal const int SnapshotLimit = 16 * 1024 * 1024;
    internal static readonly UTF8Encoding Utf8 = new(false, true);
    internal static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    internal static string Confined(string root, string relative)
    {
        if (!Path.IsPathFullyQualified(root) || Path.IsPathRooted(relative) || relative.Split('/', '\\').Any(InvalidPathPart))
            throw new InvalidDataException("Expected a configured absolute root and a relative path without traversal.");
        var canonicalRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var candidate = Path.GetFullPath(relative, canonicalRoot);
        var fromRoot = Path.GetRelativePath(canonicalRoot, candidate);
        if (fromRoot == ".." || fromRoot.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) || Path.IsPathRooted(fromRoot))
            throw new InvalidDataException("Path is outside the configured root.");
        VerifyNoLinks(candidate);
        return candidate;
    }

    static bool InvalidPathPart(string part) => part.Length == 0 || part is ".." or "." || part.Contains(':') ||
        (OperatingSystem.IsWindows() && (part.EndsWith('.') || part.EndsWith(' ') || IsWindowsDevice(part.Split('.')[0])));

    static bool IsWindowsDevice(string part) => part.ToUpperInvariant() is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
        (part.Length == 4 && (part.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || part.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)) &&
            part[3] is (>= '0' and <= '9') or '¹' or '²' or '³');

    internal static void VerifyNoLinks(string path)
    {
        for (string? entry = path; !string.IsNullOrEmpty(entry); entry = Path.GetDirectoryName(entry))
        {
            try
            {
                if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Symbolic links and reparse points are not allowed.");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
    }

    internal static async Task<byte[]> Read(string path, int limit, CancellationToken cancellationToken)
    {
        VerifyNoLinks(path);
        await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 8192, FileOptions.Asynchronous);
        var length = file.Length;
        if (length > limit) throw new InvalidDataException("File exceeds the supported size.");
        var bytes = new byte[(int)length];
        await file.ReadExactlyAsync(bytes, cancellationToken);
        if (file.ReadByte() != -1) throw new IOException("Input changed during reading.");
        VerifyNoLinks(path);
        return bytes;
    }

    internal static async Task Replace(string path, string content, CancellationToken cancellationToken)
    {
        VerifyNoLinks(path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".forever-atlas-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                await stream.WriteAsync(Utf8.GetBytes(content), cancellationToken);
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            VerifyNoLinks(path);
            VerifyNoLinks(temporary);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (created && File.Exists(temporary))
            {
                VerifyNoLinks(temporary);
                File.Delete(temporary);
            }
        }
    }
}
