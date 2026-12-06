using System.Security.Cryptography;
using System.Text.Json;

namespace ForeverAtlas.Settings.Blizzard;

internal static class BlizzardFiles
{
    internal const int FileLimit = 16 * 1024;
    const UnixFileMode UserOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    internal static string PathFor(string directory, string file, bool create)
    {
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        if (!Path.IsPathFullyQualified(root)) throw new IOException();
        var path = Path.Combine(root, "ForeverAtlas", directory);
        if (create)
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
            else Directory.CreateDirectory(path, UserOnly);
        }
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint) ||
                (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(path) & ~UserOnly) != 0)) throw new IOException();
        }
        catch (Exception error) when (!create && (error is FileNotFoundException or DirectoryNotFoundException)) { }
        return Path.Combine(path, file);
    }

    internal static byte[]? Read(string path)
    {
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new IOException();
            using var file = File.OpenRead(path);
            if (file.Length is < 1 or > FileLimit) throw new IOException();
            var contents = new byte[file.Length];
            file.ReadExactly(contents);
            return contents;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
    }

    internal static void Write(string path, ReadOnlySpan<byte> contents)
    {
        var temporary = path + ".tmp";
        Delete(temporary);
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var file = new FileStream(temporary, options)) file.Write(contents);
            File.Move(temporary, path, overwrite: true);
        }
        finally { Delete(temporary); }
    }

    internal static void Delete(string path)
    {
        try { File.Delete(path); }
        catch (DirectoryNotFoundException) { }
    }

    internal static bool IsStorageFailure(Exception error) => error is IOException or UnauthorizedAccessException or CryptographicException or JsonException;
}
