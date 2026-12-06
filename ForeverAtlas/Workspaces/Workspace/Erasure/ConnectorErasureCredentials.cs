using System.Security.Cryptography;

namespace ForeverAtlas.Workspaces.Workspace.Erasure;

/// <summary>Instance-local workspace credentials, outside Chronicle and the workspace backup schema.</summary>
internal sealed class ConnectorErasureCredentials(string directory)
{
    const int SecretSize = 32;
    internal const int TokenLength = 2 * SecretSize;
    const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    const UnixFileMode PrivateDirectory = PrivateFile | UnixFileMode.UserExecute;

    internal static ConnectorErasureCredentials FromConfiguration(IConfiguration configuration) => new(
        configuration["LocalWeb:ConnectorCredentialDirectory"] ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify),
            "ForeverAtlas", "connector-erasure"));

    internal string Issue(Guid workspace)
    {
        if (!Path.IsPathFullyQualified(directory)) throw new IOException();
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
        else Directory.CreateDirectory(directory, PrivateDirectory);
        VerifyDirectory();

        var secret = RandomNumberGenerator.GetBytes(SecretSize);
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = PrivateFile;
            using (var file = new FileStream(temporary, options))
            {
                created = true;
                file.Write(SHA256.HashData(secret));
                file.Flush(flushToDisk: true);
            }
            File.Move(temporary, PathFor(workspace), overwrite: true);
            created = false;
            return Convert.ToHexString(secret);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
            if (created) File.Delete(temporary);
        }
    }

    internal bool Matches(Guid workspace, string secret)
    {
        if (secret.Length != TokenLength || !secret.All(Uri.IsHexDigit)) return false;
        try
        {
            VerifyDirectory();
            var path = PathFor(workspace);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return false;
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            Span<byte> stored = stackalloc byte[SecretSize];
            if (file.Length != stored.Length) return false;
            file.ReadExactly(stored);
            return CryptographicOperations.FixedTimeEquals(stored, SHA256.HashData(Convert.FromHexString(secret)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    internal bool Revoke(Guid workspace)
    {
        try
        {
            VerifyDirectory();
            var path = PathFor(workspace);
            File.Delete(path);
            _ = File.GetAttributes(path);
            return false;
        }
        catch (Exception error) when (error is DirectoryNotFoundException or FileNotFoundException) { return true; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    void VerifyDirectory()
    {
        if (!Path.IsPathFullyQualified(directory) || (File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0 ||
            (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(directory) & ~PrivateDirectory) != 0))
            throw new IOException();
    }

    string PathFor(Guid workspace) => Path.Combine(directory, $"{workspace:N}.sha256");
}
