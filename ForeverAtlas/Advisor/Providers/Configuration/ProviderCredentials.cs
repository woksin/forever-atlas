using Microsoft.AspNetCore.DataProtection;

namespace ForeverAtlas.Advisor.Providers.Configuration;

internal sealed class ProviderCredentials
{
    static readonly string DefaultDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas", "advisor-credentials");
    readonly IDataProtector _protector;
    readonly string _directory;

    public ProviderCredentials(IDataProtectionProvider protection) : this(protection, DefaultDirectory) { }

    internal ProviderCredentials(IDataProtectionProvider protection, string directory)
    {
        _protector = protection.CreateProtector("ForeverAtlas.Advisor.ProviderCredentials.v1");
        _directory = directory;
    }

    public ProviderCredentialId Store(string key)
    {
        if (!Path.IsPathFullyQualified(_directory)) throw new IOException();
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(_directory);
        else Directory.CreateDirectory(_directory, userOnly);
        if (File.GetAttributes(_directory).HasFlag(FileAttributes.ReparsePoint) ||
            (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(_directory) & ~userOnly) != 0)) throw new IOException();

        var id = new ProviderCredentialId(Guid.NewGuid());
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var protectedKey = _protector.CreateProtector(id.Value.ToString("N")).Protect(key);
        using var file = new FileStream(PathFor(id), options);
        using var writer = new StreamWriter(file);
        writer.Write(protectedKey);
        return id;
    }

    public string Read(ProviderCredentialId id) =>
        _protector.CreateProtector(id.Value.ToString("N")).Unprotect(File.ReadAllText(PathFor(id)));

    public void Remove(ProviderCredentialId? id)
    {
        if (id is not null) File.Delete(PathFor(id));
    }

    public int RemoveOrphans(IReadOnlySet<ProviderCredentialId> referenced, DateTimeOffset now, TimeSpan grace)
    {
        if (!Path.IsPathFullyQualified(_directory)) throw new IOException();
        var directory = new DirectoryInfo(_directory);
        try
        {
            if ((File.GetAttributes(_directory) & FileAttributes.ReparsePoint) != 0) return 0;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return 0; }
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(_directory) & ~userOnly) != 0) throw new IOException();

        const int maxFiles = 1024;
        var files = directory.EnumerateFiles("*.protected").Take(maxFiles + 1).ToArray();
        if (files.Length > maxFiles) throw new IOException();
        var cutoff = (now - grace).UtcDateTime;
        return files.Count(file => TryRemoveOrphan(file, referenced, cutoff));
    }

    static bool TryRemoveOrphan(FileInfo file, IReadOnlySet<ProviderCredentialId> referenced, DateTime cutoff)
    {
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(file.Name), "N", out var id) || referenced.Contains(new(id))) return false;
        try
        {
            if ((file.Attributes & FileAttributes.ReparsePoint) != 0 || file.LastWriteTimeUtc >= cutoff) return false;
            file.Delete();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    string PathFor(ProviderCredentialId id) => Path.Combine(_directory, $"{id.Value:N}.protected");
}
