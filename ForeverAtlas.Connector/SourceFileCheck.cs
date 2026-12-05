namespace ForeverAtlas.Connector;

internal static class SourceFileCheck
{
    const int AccountEntryLimit = 128;
    const string EmptyFile = "SavedVariables is empty. Enable the addon, log in, then log out or use /reload.";

    internal static string AccountDirectory(string path) => Path.GetDirectoryName(Path.GetDirectoryName(path)!)!;

    internal static (DateTimeOffset? LastWrite, string? Issue) Probe(string path)
    {
        try
        {
            LocalFiles.VerifyNoLinks(path);
            if (FolderIssue(path) is { } issue) return (null, issue);
            return ProbeFile(path);
        }
        catch (Exception error) when (Missing(error))
        {
            return (null, "SavedVariables file is missing. Enable the addon, log in, then log out or use /reload.");
        }
        catch (UnauthorizedAccessException)
        {
            return (null, "SavedVariables path is unreadable. Check permissions for the Connector's OS user.");
        }
        catch (IOException)
        {
            return (null, "SavedVariables path is unreadable or locked. Let the game finish saving, close other tools using the file, and retry.");
        }
        catch (Exception error) when (Errors.IsExpected(error))
        {
            return (null, "SavedVariables path could not be checked safely. Check the configuration with discover.");
        }
    }

    static (DateTimeOffset? LastWrite, string? Issue) ProbeFile(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0)
            return (null, "SavedVariables is not an ordinary file. Check the configured source with discover.");

        // Unix FIFOs have zero length, and opening one could block. Peek at size before opening.
        if (!OperatingSystem.IsWindows() && new FileInfo(path).Length == 0) return (null, EmptyFile);
        using var handle = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return RandomAccess.GetLength(handle) switch
        {
            0 => (null, EmptyFile),
            > LocalFiles.SnapshotLimit => (null, "SavedVariables exceeds the 16 MiB import limit. Check the source file or review the addon's data in game."),
            _ => (new DateTimeOffset(File.GetLastWriteTimeUtc(handle)), null)
        };
    }

    static string? FolderIssue(string file)
    {
        var variables = Path.GetDirectoryName(file)!;
        var account = AccountDirectory(file);
        var accounts = Path.GetDirectoryName(account)!;
        foreach (var (path, name) in new[] { (Path.GetDirectoryName(accounts)!, "WTF"), (accounts, "WTF/Account"),
                     (account, "Configured account"), (variables, "SavedVariables") })
        {
            try
            {
                if (!File.GetAttributes(path).HasFlag(FileAttributes.Directory))
                    return $"{name} is not a folder. Check the configured source with discover.";
            }
            catch (Exception error) when (Missing(error))
            {
                return $"{name} folder is missing. Log in and out once, then check the configured source with discover.";
            }
        }
        return null;
    }

    internal static string? RealmFolderNote(string account)
    {
        try
        {
            LocalFiles.VerifyNoLinks(account);
            var entries = Directory.EnumerateFileSystemEntries(account, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false });
            var checkedEntries = 0;
            foreach (var entry in entries)
            {
                if (++checkedEntries > AccountEntryLimit) return "Realm folders could not be verified within the local scan limit.";
                if (IsRealmFolder(entry)) return null;
            }
            return "No realm folder found under this account. For character data, log in to the intended character, then log out or use /reload.";
        }
        catch (Exception error) when (Missing(error)) { return null; }
        catch (Exception error) when (Errors.IsExpected(error)) { return "Realm folders could not be checked. Verify the account folder and its permissions."; }
    }

    static bool IsRealmFolder(string entry) => !string.Equals(Path.GetFileName(entry), "SavedVariables", StringComparison.OrdinalIgnoreCase) &&
        (File.GetAttributes(entry) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == FileAttributes.Directory;

    internal static DateTimeOffset? AccountSettingsWrite(string account)
    {
        try
        {
            var marker = LocalFiles.Confined(account, "config-cache.wtf");
            if ((File.GetAttributes(marker) & (FileAttributes.Directory | FileAttributes.Device)) != 0) return null;
            var written = new DateTimeOffset(File.GetLastWriteTimeUtc(marker));
            return written > DateTimeOffset.UnixEpoch && written <= DateTimeOffset.UtcNow ? written : null;
        }
        catch (Exception error) when (Errors.IsExpected(error)) { return null; }
    }

    static bool Missing(Exception error) => error is FileNotFoundException or DirectoryNotFoundException;
}
