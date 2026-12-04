using Microsoft.AspNetCore.DataProtection;

namespace ForeverAtlas.Advisor.Providers.Configuration;

internal sealed class ProviderCredentials(IDataProtectionProvider protection)
{
    static readonly string DirectoryPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForeverAtlas", "advisor-credentials");
    readonly IDataProtector _protector = protection.CreateProtector("ForeverAtlas.Advisor.ProviderCredentials.v1");

    public ProviderCredentialId Store(string key)
    {
        if (!Path.IsPathFullyQualified(DirectoryPath)) throw new IOException();
        const UnixFileMode userOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(DirectoryPath);
        else Directory.CreateDirectory(DirectoryPath, userOnly);
        if (File.GetAttributes(DirectoryPath).HasFlag(FileAttributes.ReparsePoint) ||
            (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(DirectoryPath) & ~userOnly) != 0)) throw new IOException();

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

    static string PathFor(ProviderCredentialId id) => Path.Combine(DirectoryPath, $"{id.Value:N}.protected");
}
