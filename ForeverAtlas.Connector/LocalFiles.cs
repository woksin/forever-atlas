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

    internal static void VerifyNoLinks(string path, bool requireExisting = false)
    {
        for (string? entry = path; !string.IsNullOrEmpty(entry); entry = Path.GetDirectoryName(entry))
        {
            try
            {
                if ((File.GetAttributes(entry) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Symbolic links and reparse points are not allowed.");
            }
            catch (FileNotFoundException) when (!requireExisting) { }
            catch (DirectoryNotFoundException) when (!requireExisting) { }
        }
    }

    internal static bool ExistsForCleanup(string path)
    {
        VerifyNoLinks(path);
        try { _ = File.GetAttributes(path); return true; }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }

    internal static void DeleteAndVerify(string path)
    {
        VerifyNoLinks(path);
        if (ExistsForCleanup(path)) File.Delete(path);
        if (ExistsForCleanup(path)) throw new IOException("Local file removal could not be verified.");
    }

    internal static FileStream OpenRead(string path)
    {
        path = Path.GetFullPath(path);
        var handle = LocalFileHandle.OpenRead(path, FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            LocalFileHandle.Verify(path, handle);
            // Native Unix reads use a non-blocking descriptor and the stream's async fallback.
            return new FileStream(handle, FileAccess.Read, bufferSize: 1, isAsync: OperatingSystem.IsWindows());
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    internal static FileStream OpenWrite(string path, FileMode mode, FileAccess access, FileOptions options = FileOptions.None, bool userOnly = false)
    {
        // Do not truncate an existing file before verifying the handle.
        if (mode is not (FileMode.CreateNew or FileMode.OpenOrCreate)) throw new ArgumentOutOfRangeException(nameof(mode));
        path = Path.GetFullPath(path);
        VerifyNoLinks(path);
        var streamOptions = new FileStreamOptions { Mode = mode, Access = access, Share = FileShare.None, BufferSize = 8192, Options = options };
        if (userOnly && !OperatingSystem.IsWindows()) streamOptions.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var file = new FileStream(path, streamOptions);
        try
        {
            LocalFileHandle.Verify(path, file.SafeFileHandle);
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    internal static async Task<byte[]> Read(string path, int limit, CancellationToken cancellationToken)
    {
        await using var file = OpenRead(path);
        return await Read(file, limit, cancellationToken);
    }

    internal static async Task<byte[]> Read(FileStream file, int limit, CancellationToken cancellationToken)
    {
        var length = file.Length;
        if (length > limit) throw new InvalidDataException("File exceeds the supported size.");
        var bytes = new byte[(int)length];
        await file.ReadExactlyAsync(bytes, cancellationToken);
        // No read-ahead: consume at most the opened length plus a single change-detection byte.
        if (await file.ReadAsync(new byte[1], cancellationToken) != 0)
        {
            if (length == limit) throw new InvalidDataException("File exceeds the supported size.");
            throw new IOException("Input changed during reading.");
        }
        return bytes;
    }

    internal static async Task Replace(string path, string content, CancellationToken cancellationToken, bool userOnly = false)
    {
        VerifyNoLinks(path);
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".forever-atlas-{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            await using (var stream = OpenWrite(temporary, FileMode.CreateNew, FileAccess.Write, userOnly: userOnly))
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
