using ForeverAtlas.Settings.Addons.ErrorDigest;

namespace ForeverAtlas.Connector;

/// <summary>Reads only account-level !BugGrabber.lua files beneath the explicitly approved install.</summary>
internal static class BugGrabberSource
{
    const string Store = "SavedVariables/!BugGrabber.lua";
    const int MaximumTotalBytes = 8 * 1024 * 1024;
    const int MaximumPrivateNames = 2048;

    internal static async Task<AddonErrorReport> Read(ConnectorSettings settings, AddonReport inventory, CancellationToken cancellationToken)
    {
        try
        {
            var install = settings.AddonsInstallPath();
            var accounts = Directories(LocalFiles.Confined(install, "WTF/Account"), AddonInventory.MaximumAccounts, mayBeMissing: true);
            var privateNames = ReadPrivateNames(accounts, cancellationToken);
            var stores = new List<BugGrabberFile.Entry>();
            var remaining = MaximumTotalBytes;
            var found = false;
            foreach (var account in accounts)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var result = await ReadStore(account, remaining, cancellationToken);
                if (result is not { } store) continue;
                found = true;
                remaining -= store.Bytes;
                stores.AddRange(store.Entries);
            }
            if (!found) return new(ErrorCaptureState.Missing, false, []);
            var versions = inventory.Addons.GroupBy(addon => addon.Folder, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First().Version, StringComparer.OrdinalIgnoreCase);
            return BugGrabberFile.Summarize(stores, versions, privateNames);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            // Unreadable, unsafe, malformed and over-budget stores are not evidence of no errors.
            return new(ErrorCaptureState.Unavailable, false, []);
        }
    }

    static async Task<(BugGrabberFile.Entry[] Entries, int Bytes)?> ReadStore(string account, int budget, CancellationToken cancellationToken)
    {
        var path = LocalFiles.Confined(account, Store);
        try
        {
            await using var file = LocalFiles.OpenRead(path);
            if (file.Length is <= 0 or > BugGrabberFile.MaximumFileBytes || file.Length > budget)
                throw new InvalidDataException("The error store exceeds the read budget or is not initialized.");
            var data = await LocalFiles.Read(file, (int)file.Length, cancellationToken);
            return (BugGrabberFile.Read(LocalFiles.Utf8.GetString(data)) ?? throw new InvalidDataException("Unrecognized error store."), data.Length);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    static string[] ReadPrivateNames(string[] accounts, CancellationToken cancellationToken)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in accounts.SelectMany(account => AccountNames(account, cancellationToken)))
        {
            names.Add(name);
            if (names.Count > MaximumPrivateNames) throw new InvalidDataException("Too many character names to check for masking.");
        }
        return names.ToArray();
    }

    static IEnumerable<string> AccountNames(string account, CancellationToken cancellationToken)
    {
        yield return Path.GetFileName(account);
        foreach (var realm in Directories(account, AddonInventory.MaximumRealms + 1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.Equals(Path.GetFileName(realm), "SavedVariables", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var character in Directories(realm, AddonInventory.MaximumCharacters)) yield return Path.GetFileName(character);
        }
    }

    static string[] Directories(string root, int limit, bool mayBeMissing = false)
    {
        try
        {
            LocalFiles.VerifyNoLinks(root);
            var directories = Directory.EnumerateDirectories(root).Take(limit + 1).ToArray();
            if (directories.Length > limit) throw new InvalidDataException("The add-on error scan directory budget was exceeded.");
            return directories.Order(StringComparer.Ordinal).Select(directory => LocalFiles.Confined(root, Path.GetFileName(directory))).ToArray();
        }
        catch (DirectoryNotFoundException) when (mayBeMissing) { return []; }
    }
}
