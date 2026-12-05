using ForeverAtlas.Advisor.Providers.Configuration;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Settings.Storage.SyncedFolder;

/// <summary>Only the presence of a known synced-folder path; the path itself never leaves this check.</summary>
[ReadModel]
public record SyncedFolderStatus(bool Detected)
{
    public static SyncedFolderStatus CheckSyncedFolder(IConfiguration configuration, IHttpContextAccessor requests)
    {
        if (requests.HttpContext?.Request is not { } request ||
            !ProviderDestination.IsLoopbackHost(request.Host.Host.ToLowerInvariant()) ||
            !LocalRequest.IsSameOrigin(request, requireOrigin: false)) return new(false);

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return new(IsSynced(configuration["Storage:ChronicleDatabasePath"], home) ||
            IsSynced(SqlitePath(configuration.GetConnectionString("Cratis")), home));
    }

    static string? SqlitePath(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return null;
        try
        {
            var sqlite = new SqliteConnectionStringBuilder(connectionString);
            return sqlite.Mode == SqliteOpenMode.Memory ? null : sqlite.DataSource;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    // Local heuristic, not a filesystem crawl. Normalize relative paths and dot segments, without logging any errors.
    internal static bool IsSynced(string? databasePath, string home)
    {
        if (string.IsNullOrWhiteSpace(databasePath) || databasePath == ":memory:" || databasePath.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
            if (directory is null) return false;
            if (!string.IsNullOrEmpty(home))
            {
                var relative = Path.GetRelativePath(home, directory);
                if (EqualsFolder(relative.Split(Path.DirectorySeparatorChar)[0], "Sync")) return true; // Syncthing default ~/Sync
            }

            return directory.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(IsKnownFolder);
        }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or IOException)
        {
            return false;
        }
    }

    static bool IsKnownFolder(string name) =>
        EqualsFolder(name, "Dropbox") || name.StartsWith("Dropbox (", StringComparison.OrdinalIgnoreCase) ||
        EqualsFolder(name, "OneDrive") || name.StartsWith("OneDrive - ", StringComparison.OrdinalIgnoreCase) ||
        EqualsFolder(name, "Mobile Documents") || EqualsFolder(name, "iCloudDrive") || EqualsFolder(name, "iCloud Drive") ||
        EqualsFolder(name, "Google Drive") || EqualsFolder(name, "GoogleDrive") || EqualsFolder(name, "My Drive") ||
        name.StartsWith("GoogleDrive-", StringComparison.OrdinalIgnoreCase) ||
        EqualsFolder(name, "Syncthing");

    static bool EqualsFolder(string candidate, string name) => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase);
}
