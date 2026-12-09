using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace ForeverAtlas.Settings.Blizzard.Profile;

internal sealed class ProfileSecrets(IDataProtectionProvider protection, BlizzardConfiguration configuration)
{
    internal BlizzardAccess? Read(Guid workspace)
    {
        if (BlizzardFiles.Read(PathFor(workspace)) is not { } encrypted) return null;
        var clear = Protector(workspace).Unprotect(encrypted);
        try
        {
            var access = JsonSerializer.Deserialize<BlizzardAccess>(clear);
            return BlizzardAccess.ValidToken(access?.Token) ? access : null;
        }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }

    internal void Write(Guid workspace, BlizzardAccess access)
    {
        var clear = JsonSerializer.SerializeToUtf8Bytes(access);
        try { BlizzardFiles.Write(PathFor(workspace, create: true), Protector(workspace).Protect(clear)); }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }

    internal bool Exists(Guid workspace) => FileExists(PathFor(workspace)) || FileExists(PathFor(workspace) + ".tmp");

    internal void Remove(Guid workspace)
    {
        var path = PathFor(workspace);
        BlizzardFiles.Delete(path);
        BlizzardFiles.Delete(path + ".tmp");
    }

    static string PathFor(Guid workspace, bool create = false) => BlizzardFiles.PathFor("blizzard-credentials", $"{workspace:N}.dat", create);

    // Bind the credential to the workspace, region and registered client. No credential ID enters Chronicle.
    IDataProtector Protector(Guid workspace)
    {
        var client = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes($"{configuration.Region}:{configuration.ClientId}")));
        return protection.CreateProtector("ForeverAtlas.Blizzard.Profile.v1", workspace.ToString("N"), client);
    }

    static bool FileExists(string path)
    {
        try { _ = File.GetAttributes(path); return true; }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }
}
